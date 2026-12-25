package com.modelist.cekirdek

import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import kotlinx.coroutines.suspendCancellableCoroutine
import kotlinx.coroutines.withContext
import kotlinx.coroutines.withTimeoutOrNull
import java.io.IOException
import java.time.LocalDate
import java.util.Base64
import kotlin.concurrent.thread

/** Bilgisayarla bağın hâli. */
enum class Hat { Baglaniyor, Canli, CevapYok, InternetYok }

/**
 * Bilgisayardan kayıtları alır, telefonda işaretlenen izinleri ona iletir. Uygulama ekrandayken bilgisayara sorar ve
 * değişiklikleri dinler; ekranda değilken arada bir yalnız sunucuda duran son pakete bakılır, bilgisayara sorulmaz.
 */
class Esitleyici(
    private val anahtar: Anahtar,
    private val cihaz: String,
    private val ntfy: Ntfy,
    private val kayitlar: () -> Kayitlar,
    /** Kayıtları verilenle değiştirip saklar; arada başka bir değişiklik giremez. */
    private val degistir: ((Kayitlar) -> Kayitlar) -> Unit,
    private val kaldirildi: () -> Unit = {},
) {
    val hat = MutableStateFlow(Hat.Baglaniyor)
    private val cevap = MutableStateFlow(0)     // gelen her paket bir artırır

    private fun zarf(m: Mesaj): ByteArray? {
        if (m.dosya == null) return runCatching { Base64.getDecoder().decode(m.yazi) }.getOrNull()
        repeat(3) {
            try { return ntfy.indir(m.dosya) } catch (e: NtfyHatasi) { return null } catch (e: IOException) { Thread.sleep(500) }
        }
        return null
    }

    /** Mesajı açıp kayıtlara ekler; bizim paketimiz değilse ya da dosyası silinmişse false. */
    @Synchronized private fun isle(m: Mesaj): Boolean {
        if (m.no == kayitlar().mesaj) return true
        val paket = zarf(m)?.let { anahtar.ac(it) } ?: return false
        if (Kayitlar.kaldirildi(paket)) { kaldirildi(); return true }
        var bizim = true
        degistir { k -> k.birlestir(paket, m.no, m.zaman) ?: k.also { bizim = false } }
        return bizim
    }

    /** Sunucuda duran son paketi alır. Bilgisayar kapalıyken de çalışır. */
    fun sonuncu() {
        val son = ntfy.cek(anahtar.konu, "latest").lastOrNull() ?: return
        // Büyük paketin dosyası üç saatte silinir; o zaman ondan önceki kısa paketlere bakılır.
        if (!isle(son)) ntfy.cek(anahtar.konu, "all").asReversed().any { it.zaman >= kayitlar().zaman && isle(it) }
    }

    private fun yolla(istek: String, bekleyen: String? = null) =
        ntfy.gonder(anahtar.telefonKonusu, Base64.getEncoder().encodeToString(anahtar.kapat("istek=1\n$istek\n")), bekleyen)

    /** Telefonda bu günden öncesi tam, bilgisayarın daha bilmediği izinler şunlar. */
    private fun bende(k: Kayitlar) = (k.tamGun?.let { "bende=$it\n" } ?: "") + k.bekleyen.values.joinToString("") { "izin=${it.yaz()}\n" }

    /** Bilgisayardan eksik günleri ister. Anlık kopukluğa karşı üç kez dener. */
    private suspend fun iste() {
        repeat(3) { i ->
            try { return yolla(bende(kayitlar()) + "izle=1\ncihaz=$cihaz") } catch (e: IOException) { if (i == 2) throw e }
            delay(3_000)
        }
    }

    /**
     * Bekleyen izinleri iletir: bilgisayar açıksa hemen öğrenir, kapalıysa üç gün içinde açılınca. Ulaşan izinleri verir.
     * Bilgisayar öğrenince gönderdiği pakette görünür.
     */
    fun izinYolla(): Map<LocalDate, Izin> {
        val k = kayitlar()
        if (k.bekleyen.isEmpty()) return k.bekleyen
        val istek = bende(k) + "cihaz=$cihaz"
        yolla(istek)
        yolla(istek, "izin")
        return k.bekleyen
    }

    /** Bağlantı telefondan kaldırıldı: bilgisayar artık göndermesin. */
    fun kaldir() = yolla("kaldir=1")

    /** Uygulama ekranda olduğu sürece çalışır, iptal edilince bağlantıyı bırakır. */
    suspend fun izle() {
        hat.value = Hat.Baglaniyor
        var bekle = 1_000L
        while (true) {
            try {
                withContext(Dispatchers.IO) { sonuncu() }
                dinle { bekle = 1_000L }
            } catch (e: CancellationException) {
                throw e
            } catch (e: Exception) {
                hat.value = if (e is NtfyHatasi) Hat.CevapYok else Hat.InternetYok
            }
            delay(bekle)
            bekle = minOf(bekle * 2, 30_000L)
        }
    }

    private suspend fun dinle(acildi: () -> Unit) = coroutineScope {
        val acik = CompletableDeferred<Unit>()
        val sor = launch(Dispatchers.IO) {
            acik.await()
            var kisa = 15_000L
            while (true) {
                val once = cevap.value
                val geldi = try {
                    iste()
                    withTimeoutOrNull(CEVAP_MS) { cevap.first { it != once } } != null
                } catch (e: IOException) { false }
                if (!geldi) hat.value = Hat.CevapYok
                // Cevap gelmediyse ya da eksik gün kaldıysa önce sık, sonra seyrek yeniden sorulur
                if (geldi && kayitlar().let { it.tamGun == it.bugun }) { kisa = 15_000L; delay(SORMA_MS) }
                else { delay(kisa); kisa = minOf(kisa * 2, SORMA_MS) }
            }
        }
        val akis = ntfy.Akis(anahtar.konu, kayitlar().mesaj.ifEmpty { "1m" })
        try {
            suspendCancellableCoroutine { devam ->
                devam.invokeOnCancellation { akis.close() }
                thread(name = "dinle", isDaemon = true) {
                    devam.resumeWith(runCatching {
                        akis.oku(
                            acildi = {
                                acildi()
                                if (hat.value == Hat.InternetYok) hat.value = Hat.Baglaniyor
                                acik.complete(Unit)
                            },
                            gelen = { if (isle(it)) { cevap.value++; hat.value = if (kayitlar().kapandi) Hat.CevapYok else Hat.Canli } },
                        )
                    })
                }
            }
        } finally { sor.cancel() }
    }

    companion object {
        /** Bilgisayar açıksa bu sürede cevap verir. */
        const val CEVAP_MS = 12_000L
        /** Bilgisayar, sorulduktan sonra dört buçuk dakika boyunca değişiklikleri yollar. */
        const val SORMA_MS = 240_000L
        /** Bekleyen izin sunucuda üç gün durur; bilgisayar o kadar açılmadıysa bu süre dolunca yeniden yazılır. */
        const val IZIN_SN = 60 * 3600L
    }
}
