package com.modelist.cekirdek

import org.json.JSONObject
import java.io.Closeable
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import kotlin.concurrent.thread

/** Sunucudaki bir mesaj: ya kısa bir yazı ya da indirilecek dosya. */
class Mesaj(val no: String, val zaman: Long, val yazi: String, val dosya: String?)

/** Sunucu cevap verdi ama kabul etmedi; 429 günlük sınırın dolduğudur. */
class NtfyHatasi(val kod: Int) : IOException("ntfy $kod")

/** ntfy.sh: telefon ile bilgisayar başka ağlarda olduğu için şifreli paketler oradan geçer. Mesajı on iki saat, dosyayı üç saat saklar. */
class Ntfy(private val sunucu: String = "https://ntfy.sh") {
    private fun baglan(adres: String, okumaMs: Int) = (URL(adres).openConnection() as HttpURLConnection).apply {
        connectTimeout = 15_000
        readTimeout = okumaMs
        setRequestProperty("User-Agent", "Modelist-telefon")
    }

    private fun denetle(c: HttpURLConnection) { if (c.responseCode !in 200..299) throw NtfyHatasi(c.responseCode) }

    private fun mesaj(satir: String): Mesaj? {
        val j = runCatching { JSONObject(satir) }.getOrNull() ?: return null
        if (j.optString("event") != "message") return null
        return Mesaj(j.optString("id"), j.optLong("time"), j.optString("message"), j.optJSONObject("attachment")?.optString("url"))
    }

    /**
     * [bekleyen] verilirse mesaj üç gün sonrası için yazılır: bilgisayar kapalıysa o kadar bekler, açılınca vaktinden önce de
     * okuyabilir. Aynı adla yenisi yazılınca eskisinin yerine geçer.
     */
    fun gonder(konu: String, yazi: String, bekleyen: String? = null) {
        val v = yazi.toByteArray()
        val c = baglan("$sunucu/$konu", 20_000).apply {
            requestMethod = "POST"
            doOutput = true
            setRequestProperty("Content-Type", "text/plain")
            if (bekleyen != null) {
                setRequestProperty("Delay", "3 days")
                setRequestProperty("X-Sequence-ID", bekleyen)
            }
            setFixedLengthStreamingMode(v.size)
        }
        try { c.outputStream.use { it.write(v) }; denetle(c) } finally { c.disconnect() }
    }

    /** Bekletmeden çeker; [since]: "latest" yalnız sonuncu, "all" saklananların hepsi. */
    fun cek(konu: String, since: String): List<Mesaj> {
        val c = baglan("$sunucu/$konu/json?poll=1&since=$since", 20_000)
        try { denetle(c); return c.inputStream.bufferedReader().useLines { l -> l.mapNotNull(::mesaj).toList() } } finally { c.disconnect() }
    }

    fun indir(adres: String): ByteArray {
        val c = baglan(adres, 30_000)
        try { denetle(c); return c.inputStream.use { it.readBytes() } } finally { c.disconnect() }
    }

    /** Açık kalan bağlantı: yeni mesajlar geldikçe okunur. */
    inner class Akis(private val konu: String, private val since: String) : Closeable {
        @Volatile private var c: HttpURLConnection? = null
        @Volatile private var kapali = false

        /** Bağlantı kapanınca döner. */
        fun oku(acildi: () -> Unit, gelen: (Mesaj) -> Unit) {
            // Sunucu 45 saniyede bir yoklama satırı yollar; bir buçuk dakika ses çıkmazsa bağlantı kopmuştur.
            val b = baglan("$sunucu/$konu/json?since=$since", 90_000)
            c = b
            try {
                denetle(b)
                if (kapali) return
                acildi()
                val okur = b.inputStream.bufferedReader()
                while (!kapali) mesaj(okur.readLine() ?: return)?.let(gelen)
            } finally { b.disconnect() }
        }

        /** Her iş parçacığından çağrılabilir. Şifreli bağlantıyı kapatmak ağa yazdığı için kendi iş parçacığında kapanır. */
        override fun close() {
            kapali = true
            val b = c ?: return
            thread(isDaemon = true) { b.disconnect() }
        }
    }
}
