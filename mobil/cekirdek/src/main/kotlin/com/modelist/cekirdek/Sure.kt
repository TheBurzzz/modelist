package com.modelist.cekirdek

/** Süre yazıları; bilgisayardaki Sure.cs'in aynısı. */
object Sure {
    private fun iki(n: Int) = n.toString().padStart(2, '0')

    /** "3 sa 20 dk", "45 dk", "3 sa" */
    fun uzun(saniye: Int): String {
        val dk = maxOf(0, saniye) / 60
        val s = dk / 60
        val k = dk % 60
        return if (s == 0) "$k dk" else if (k == 0) "$s sa" else "$s sa $k dk"
    }

    /** Kalan süre: yukarı yuvarlar, son saniyelerde "1 dk" der. */
    fun kalan(saniye: Int) = uzun((saniye + 59) / 60 * 60)

    /** Takvim kutusu için: "3:20" */
    fun kisa(saniye: Int): String = maxOf(0, saniye).let { "${it / 3600}:${iki(it / 60 % 60)}" }

    /** "1:24:37" */
    fun kronometre(saniye: Int): String = maxOf(0, saniye).let { "${kisa(it)}:${iki(it % 60)}" }

    /** Toplamlar için: bir saatin altında dakika, üstünde yalnız saat ("86 sa"). */
    fun toplam(saniye: Int) = if (saniye < 3600) uzun(saniye) else "${saniye / 3600} sa"

    /** Kısa bakılan yerler: "40 sn", "2 dk" */
    fun saniyeli(saniye: Int) = if (saniye < 60) "$saniye sn" else uzun(saniye)

    /** Günün dakikası: "09:05" */
    fun saat(dakika: Int) = "${iki(dakika / 60 % 24)}:${iki(dakika % 60)}"

    /** "11:24'te", "12:00'de": saatin okunuşuna uyan ekle. */
    fun saatte(dakika: Int): String {
        val sa = dakika / 60 % 24
        val dk = dakika % 60
        val n = if (dk == 0) sa else dk
        val ek = if (n % 10 != 0) when (n % 10) {
            3, 4, 5 -> "te"
            6, 9 -> "da"
            else -> "de"
        } else when (n) {
            20, 50 -> "de"
            40 -> "ta"
            else -> "da"
        }
        return "${saat(dakika)}'$ek"
    }
}
