package com.modelist.cekirdek

import java.time.LocalDate
import java.time.LocalDateTime
import java.time.format.DateTimeFormatter
import java.time.temporal.ChronoUnit

/**
 * Bir günün izin işareti ve ne zaman konduğu. Bilgisayardaki ile telefondaki takvimden en son yapılan geçerlidir.
 * [durum]: [YOK], [IZINLI] ya da [KAYIT_SILINDI] (izinli; o gün yazılanlar onun değilmiş, silinir).
 */
data class Izin(val gun: LocalDate, val durum: Int, val an: LocalDateTime) {
    val izinli get() = durum != YOK
    fun yaz() = "$gun|$durum|${an.format(BICIM)}"

    companion object {
        const val YOK = 0
        const val IZINLI = 1
        const val KAYIT_SILINDI = 2
        private val BICIM = DateTimeFormatter.ofPattern("yyyy-MM-dd'T'HH:mm:ss")

        fun oku(s: String): Izin? {
            val p = s.split('|')
            val durum = p.getOrNull(1)?.toIntOrNull()
            if (p.size != 3 || durum !in YOK..KAYIT_SILINDI) return null
            return Izin(Kayitlar.tarih(p[0]) ?: return null, durum!!, runCatching { LocalDateTime.parse(p[2], BICIM) }.getOrNull() ?: return null)
        }

        /** Yeni bir değişikliğin anı: saatler tutmasa da görülen son değişiklikten sonradır. */
        fun an(simdi: LocalDateTime, son: LocalDateTime?): LocalDateTime =
            simdi.truncatedTo(ChronoUnit.SECONDS).let { if (son != null && son >= it) son.plusSeconds(1) else it }
    }
}

/** Takvimde izinle ilgili hesaplar; bilgisayardaki Izin.cs'in aynısı. */
class Izinler(private val k: Kayitlar, private val z: Zincir) {
    /** Bu gün izinli işaretlenebilir mi: iş günü, halkası kapanmamış, kayıtların başlamasından önce değil. */
    fun olur(gun: LocalDate, bugun: LocalDate) = z.isGunu(gun) && !z.halka(gun) && gun >= (k.ilk ?: bugun)

    private fun gunler(gun: LocalDate): List<LocalDate> {
        val l = ArrayList<LocalDate>()
        var g = gun
        while (l.size < EN_COK && (k.izinli(g) || !z.isGunu(g))) { if (k.izinli(g)) l += g; g = g.plusDays(1) }
        return l
    }

    /** Bu günden başlayarak kaç iş günü izinli; aradaki hafta sonu ve resmî tatil sayılmaz. */
    fun say(gun: LocalDate) = gunler(gun).size

    /** İznin bittiği ilk iş günü. */
    fun donus(gun: LocalDate): LocalDate {
        var g = gun.plusDays(1)
        while (k.izinli(g) || !z.isGunu(g)) g = g.plusDays(1)
        return g
    }

    /** İzni bir iş günü uzatmak ya da kısaltmak için değişecek gün; değişemiyorsa null (en az bir gün kalır, çizilmiş güne uzamaz). */
    fun uc(gun: LocalDate, uzat: Boolean): LocalDate? {
        val l = gunler(gun)
        if (!uzat) return if (l.size < 2) null else l.last()
        if (l.isEmpty() || l.size >= EN_COK) return null
        return donus(l.last()).takeIf { k.saniye(it) == 0 }
    }

    /** İzinli ama o gün için silinmemiş uzunca bir kayıt duruyor: erken çıktığı gün de olabilir, bilgisayarı başkası da kullanmış olabilir. */
    fun kayitVar(gun: LocalDate) = k.izinli(gun) && (k.saniye(gun) >= 60 || (k.goz[gun]?.toplam { true } ?: 0) >= 600)

    private companion object { const val EN_COK = 60 }
}
