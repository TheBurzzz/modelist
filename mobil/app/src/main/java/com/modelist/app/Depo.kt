package com.modelist.app

import android.content.Context
import android.os.Build
import android.provider.Settings
import android.util.AtomicFile
import com.modelist.cekirdek.Anahtar
import com.modelist.cekirdek.Esitleyici
import com.modelist.cekirdek.Izin
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Ntfy
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import java.io.File
import java.time.LocalDate
import java.time.LocalDateTime

/** Telefondaki kayıtlar ve bilgisayarla ortak anahtar. Ekranlar ile arka plandaki iş aynı nesneyi kullanır. */
object Depo {
    private lateinit var klasor: File
    private var cihaz = Build.MODEL
    private val _kayitlar = MutableStateFlow(Kayitlar.BOS)
    private val _anahtar = MutableStateFlow<Anahtar?>(null)
    val kayitlar: StateFlow<Kayitlar> = _kayitlar
    val anahtar: StateFlow<Anahtar?> = _anahtar

    /** Uygulama açıkken arka plandaki işe gerek yoktur. */
    @Volatile var ekranda = false

    @Synchronized fun ac(c: Context) {
        if (::klasor.isInitialized) return
        klasor = c.applicationContext.filesDir
        cihaz = Settings.Global.getString(c.contentResolver, Settings.Global.DEVICE_NAME)?.replace('\n', ' ')?.takeIf { it.isNotBlank() } ?: Build.MODEL
        _anahtar.value = oku("anahtar.txt")?.let { Anahtar.oku(it.trim()) }
        _kayitlar.value = oku("kayitlar.txt")?.let { runCatching { Kayitlar.oku(it) }.getOrNull() } ?: Kayitlar.BOS
    }

    private fun oku(ad: String) = runCatching { AtomicFile(File(klasor, ad)).readFully().toString(Charsets.UTF_8) }.getOrNull()

    private fun yaz(ad: String, metin: String) {
        val f = AtomicFile(File(klasor, ad))
        val o = f.startWrite()
        try { o.write(metin.toByteArray()); f.finishWrite(o) } catch (e: java.io.IOException) { f.failWrite(o) }
    }

    @Synchronized private fun degistir(f: (Kayitlar) -> Kayitlar) {
        val k = f(_kayitlar.value)
        if (k === _kayitlar.value) return
        _kayitlar.value = k
        yaz("kayitlar.txt", k.yaz())
    }

    fun esitleyici(a: Anahtar) = Esitleyici(a, cihaz, Ntfy(BuildConfig.NTFY), { _kayitlar.value }, ::degistir, ::anahtarSil)

    /** Karekod okundu. Eldeki kayıtlar yenileri gelene kadar durur. */
    fun bagla(a: Anahtar) {
        yaz("anahtar.txt", a.yazi)
        degistir { it.bastan() }
        _anahtar.value = a
    }

    // ---------------------------------------------------------------- izin
    /** Bir günü izinli yapar ya da kaldırır ([Izin]'deki durumlar). Bilgisayara [izinYolla] iletir. */
    fun izinle(gun: LocalDate, durum: Int) = degistir { it.izinle(gun, durum, LocalDateTime.now()) }

    private val iletim = Any()

    /** Bilgisayarın daha bilmediği izinleri sunucuya yazar; zaten oradaysa bir şey yapmaz. */
    fun izinYolla() = synchronized(iletim) {
        val a = _anahtar.value ?: return
        val k = _kayitlar.value
        val simdi = System.currentTimeMillis() / 1000
        if (k.bekleyen.isEmpty() || simdi - k.izinGitti in 0 until Esitleyici.IZIN_SN) return
        val giden = esitleyici(a).izinYolla()
        degistir { it.izinUlasti(giden, simdi) }
    }

    /** Bağlantı bilgisayardan kaldırıldı: kayıtlar durur, yenisi gelmez. */
    private fun anahtarSil() {
        File(klasor, "anahtar.txt").delete()
        _anahtar.value = null
    }

    /** Bağlantı telefondan kaldırıldı: telefonda hiçbir şey kalmaz. */
    fun sil() {
        anahtarSil()
        degistir { Kayitlar.BOS }
        File(klasor, "kayitlar.txt").delete()
    }
}
