package com.modelist.cekirdek

import java.time.DayOfWeek
import java.time.LocalDate
import java.time.temporal.TemporalAdjusters

fun haftaBasi(t: LocalDate): LocalDate = t.with(TemporalAdjusters.previousOrSame(DayOfWeek.MONDAY))
fun ayBasi(t: LocalDate): LocalDate = t.withDayOfMonth(1)

/** Zincir kuralı; bilgisayardaki Zincir.cs'in aynısı. [kapanan]: kaydı daha gelmeden halkası kapanan gün. */
class Zincir(private val k: Kayitlar, private val kapanan: LocalDate? = null) {
    fun resmiTatil(t: LocalDate) = t.monthValue * 100 + t.dayOfMonth in TATIL

    /** İş yerinin açık olduğu gün: hafta sonu ya da resmî tatil değil. */
    fun isGunu(t: LocalDate) = t.dayOfWeek != DayOfWeek.SUNDAY && (t.dayOfWeek != DayOfWeek.SATURDAY || k.cumartesi) && !resmiTatil(t)

    /** O gün çizmek gerekiyor mu. */
    fun zorunlu(t: LocalDate): Boolean {
        if (!isGunu(t)) return false
        val g = k.gunler[t]
        if (g != null && g.izinli) return false
        // Bilgisayara hiç dokunulmayan geçmiş gün: işte değildi.
        if (k.gelisBasi != null && k.sonGun != null && t >= k.gelisBasi && t < k.sonGun) return g != null && (g.gelis > 0 || g.saniye > 0)
        return true
    }

    /** O günün halkası kapandı: hedef doldu. */
    fun halka(t: LocalDate): Boolean = t == kapanan || k.gunler[t].let { it != null && it.saniye > 0 && it.saniye >= k.hedef(t) }

    /** Geçmişte kalmış, çizilmesi gereken ama halkası kapanmamış gün. */
    fun kacan(t: LocalDate, bugun: LocalDate) = k.ilk != null && t >= k.ilk && t < bugun && zorunlu(t) && !halka(t)

    fun say(bugun: LocalDate): Int {
        val ilk = k.ilk ?: return 0
        var n = if (halka(bugun)) 1 else 0
        var kacan = 0
        var t = bugun.minusDays(1)
        while (t >= ilk) {
            if (halka(t)) { n++; kacan = 0 } else if (zorunlu(t) && ++kacan >= 2) break
            t = t.minusDays(1)
        }
        return n
    }

    fun enUzun(bugun: LocalDate): Int {
        var t = k.ilk ?: return 0
        var en = 0
        var n = 0
        var kacan = 0
        while (t <= bugun) {
            if (halka(t)) { n++; kacan = 0; en = maxOf(en, n) } else if (t < bugun && zorunlu(t) && ++kacan >= 2) n = 0
            t = t.plusDays(1)
        }
        return en
    }

    /** Son iş günü açık kaldı: bugün de kapanmazsa zincir kırılır. */
    fun tehlikede(bugun: LocalDate): Boolean {
        val ilk = k.ilk ?: return false
        if (halka(bugun) || !zorunlu(bugun) || say(bugun) == 0) return false
        var t = bugun.minusDays(1)
        while (t >= ilk) {
            if (halka(t)) return false
            if (zorunlu(t)) return true
            t = t.minusDays(1)
        }
        return false
    }

    /** Zincirin kırıldığı gün: üst üste ikinci kaçan iş günü. */
    fun kirildi(gun: LocalDate, bugun: LocalDate): Boolean {
        if (!kacan(gun, bugun)) return false
        var kacan = 1
        var t = gun.minusDays(1)
        while (t >= k.ilk!!) {
            if (halka(t)) return kacan == 2
            if (zorunlu(t) && ++kacan > 2) return false
            t = t.minusDays(1)
        }
        return false
    }

    /** Alışkanlığa giden yolda kapanan halka sayısı. */
    val aliskanlik get() = k.gunler.keys.count(::halka)

    /** Haftanın zincirde görünen günleri: iş günleri, çizilen günler ve bugün. */
    fun haftaGunleri(bugun: LocalDate): List<LocalDate> = (0L..6L).map { haftaBasi(bugun).plusDays(it) }
        .filter { it == bugun || k.saniye(it) > 0 || !(it.dayOfWeek == DayOfWeek.SUNDAY || (it.dayOfWeek == DayOfWeek.SATURDAY && !k.cumartesi)) }

    /** Haftanın çizilmesi gereken günleri ve kapanan halkaları; [sinir]'dan sonrası sayılmaz. */
    fun hafta(pazartesi: LocalDate, sinir: LocalDate): Pair<Int, Int> {
        var gun = 0
        var kapanan = 0
        for (i in 0L..6L) {
            val t = pazartesi.plusDays(i)
            if (k.ilk == null || t < k.ilk || t > sinir) continue
            if (zorunlu(t)) gun++
            if (halka(t)) kapanan++
        }
        return gun to kapanan
    }

    /** Bu hafta hedefin artması için gereken halka: 0 tamam, -1 bu hafta artmaz. */
    fun gereken(bugun: LocalDate): Int {
        if (!k.otoHedef || k.hedefDk >= EN_COK || k.ilk == null) return -1
        val pzt = haftaBasi(bugun)
        var (gun, kapanan) = hafta(pzt, bugun)
        var kalan = if (zorunlu(bugun) && !halka(bugun)) 1 else 0
        var t = bugun.plusDays(1)
        while (t < pzt.plusDays(7)) { if (zorunlu(t)) { gun++; kalan++ }; t = t.plusDays(1) }
        if (gun < 3) return -1
        val gerek = (gun * 4 + 4) / 5 - kapanan
        return if (gerek <= 0) 0 else if (gerek <= kalan) gerek else -1
    }

    companion object {
        private val TATIL = setOf(101, 423, 501, 519, 715, 830, 1029)
        const val EN_COK = 240
        const val ADIM = 15
        /** Yeni bir alışkanlığın oturması ortalama 66 gün. */
        const val ALISKANLIK = 66
    }
}

enum class Donem { Gun, Hafta, Ay }

/** Raporda gezilebilecek dönemlerin başları, eskiden yeniye. Kayıt olmayan hafta sonları ve tatiller atlanır. */
fun donemler(k: Kayitlar, z: Zincir, d: Donem): List<LocalDate> {
    val bugun = k.bugun ?: return emptyList()
    val ilk = listOfNotNull(k.gunler.keys.firstOrNull(), k.goz.keys.firstOrNull(), bugun).min()
    return when (d) {
        Donem.Gun -> generateSequence(ilk) { it.plusDays(1) }.takeWhile { it <= bugun }.filter { it == bugun || z.zorunlu(it) || k.saniye(it) > 0 || it in k.goz }
        Donem.Hafta -> generateSequence(haftaBasi(ilk)) { it.plusDays(7) }.takeWhile { it <= bugun }
        Donem.Ay -> generateSequence(ayBasi(ilk)) { it.plusMonths(1) }.takeWhile { it <= bugun }
    }.toList()
}

enum class Gidis { KayitYok, Basinda, Iyi, Iyilesiyor, Ayni, Kotulesiyor, HedefAlti }

/** Bir haftanın ya da ayın dökümü ve gidişi; bilgisayardaki Rapor.cs'in aynısı. */
class Rapor(private val k: Kayitlar, private val z: Zincir, val bas: LocalDate, val ay: Boolean, bugun: LocalDate) {
    val son: LocalDate = sonu(bas)
    val suruyor = bugun in bas..son
    val toplam: Int
    val gunSayisi: Int
    val halkaSayisi: Int
    val isGunu: Int
    val ortalama: Int
    val oncekiOrtalama: Int
    val hedefOrtalama: Int
    val gidis: Gidis
    val oncekiBas: LocalDate = if (ay) bas.minusMonths(1) else bas.minusDays(7)

    private fun sonu(b: LocalDate) = if (ay) b.plusMonths(1).minusDays(1) else b.plusDays(6)

    private class Olcum(var gun: Int = 0, var saniye: Int = 0, var hedef: Int = 0) { val ort get() = if (gun == 0) 0 else saniye / gun }

    /** Gün başına ortalama. Bugün henüz bitmediği için aleyhine sayılmaz. */
    private fun olc(b: LocalDate, s: LocalDate, bugun: LocalDate): Olcum {
        val o = Olcum()
        val ilk = k.ilk ?: return o
        fun ekle(t: LocalDate) { o.gun++; o.saniye += k.saniye(t); o.hedef += k.hedef(t) }
        var t = maxOf(b, ilk)
        while (t <= s && t < bugun) { if (k.saniye(t) > 0 || z.zorunlu(t)) ekle(t); t = t.plusDays(1) }
        if (bugun in b..s) k.saniye(bugun).let { if (it > 0 && (o.gun == 0 || z.halka(bugun) || it >= o.ort)) ekle(bugun) }
        return o
    }

    init {
        var top = 0
        var halka = 0
        var gun = 0
        var t = bas
        while (t <= son && t <= bugun) {
            top += k.saniye(t)
            val h = z.halka(t)
            if (h) halka++
            if (h || (k.ilk != null && t >= k.ilk && t < bugun && z.zorunlu(t))) gun++
            t = t.plusDays(1)
        }
        toplam = top
        halkaSayisi = halka
        isGunu = gun
        val o = olc(bas, son, bugun)
        val onceki = olc(oncekiBas, sonu(oncekiBas), bugun)
        gunSayisi = o.gun
        ortalama = o.ort
        hedefOrtalama = if (o.gun == 0) k.hedefDk * 60 else o.hedef / o.gun
        oncekiOrtalama = if (onceki.gun > 0) onceki.ort else -1

        // Tek güne bakıp "kötüye" denmez: hafta en az iki, ay en az üç gün görülmeden yargı verilmez.
        val enAz = if (ay || onceki.gun == 0) 3 else 2
        gidis = when {
            o.gun == 0 -> if (suruyor && onceki.gun > 0) Gidis.Basinda else Gidis.KayitYok
            o.saniye >= o.hedef * 0.9 -> Gidis.Iyi
            suruyor && o.gun < enAz -> Gidis.Basinda
            onceki.gun == 0 -> Gidis.HedefAlti
            onceki.saniye == 0 -> if (o.saniye > 0) Gidis.Iyilesiyor else Gidis.Kotulesiyor
            else -> (o.ort.toDouble() / onceki.ort).let { if (it >= 1.1) Gidis.Iyilesiyor else if (it <= 0.9) Gidis.Kotulesiyor else Gidis.Ayni }
        }
    }

    /** 1: yukarı, -1: aşağı, 0: yatay ya da belirsiz. */
    val yon = when (gidis) {
        Gidis.Iyi, Gidis.Iyilesiyor -> 1
        Gidis.Kotulesiyor, Gidis.HedefAlti -> -1
        else -> 0
    }

    private val donem = if (ay) "ay" else "hafta"

    /** "geçen hafta", bitmiş dönemde "önceki hafta" */
    val oncekiAdi = (if (suruyor) "geçen " else "önceki ") + donem

    val baslik = when (gidis) {
        Gidis.Iyi -> if (suruyor) "İyi durumdasın" else "İyi bir $donem"
        Gidis.Iyilesiyor -> if (suruyor) "İyiye gidiyorsun" else "İyiye gitmişsin"
        Gidis.Ayni -> if (suruyor) "Yerinde sayıyorsun" else "Yerinde saymışsın"
        Gidis.Kotulesiyor -> if (suruyor) "Kötüye gidiyorsun" else "Kötüye gitmişsin"
        Gidis.HedefAlti -> if (suruyor) "Hedefin altındasın" else "Hedefin altında kalmış"
        Gidis.Basinda -> if (oncekiOrtalama < 0) "Yolun başındasın" else if (ay) "Ay yeni başladı" else "Hafta yeni başladı"
        Gidis.KayitYok -> "Kayıt yok"
    }

    val aciklama = when {
        gidis == Gidis.KayitYok -> if (suruyor) "Kalıp çizdiğin gün burası dolmaya başlar." else "Bu $donem kalıp çizilmemiş."
        gunSayisi == 0 -> oncekiAdi.replaceFirstChar { if (it == 'g') 'G' else 'Ö' } + " günde ${Sure.uzun(oncekiOrtalama)}."
        else -> "Günde ${Sure.uzun(ortalama)}" + if (oncekiOrtalama < 0) "  ·  hedef ${Sure.uzun(hedefOrtalama)}" else "  ·  $oncekiAdi ${Sure.uzun(oncekiOrtalama)}"
    }

    /** Kötü ya da yatay gidişte ne yapınca düzeleceği; tek somut adım. */
    val adim: String = when {
        !suruyor || gunSayisi == 0 -> ""
        gidis == Gidis.Kotulesiyor && oncekiOrtalama > ortalama -> "Günde ${Sure.kalan(oncekiOrtalama - ortalama)} fazla çizersen geçen ${if (ay) "ayı" else "haftayı"} yakalarsın."
        (gidis == Gidis.Ayni || gidis == Gidis.HedefAlti || gidis == Gidis.Iyilesiyor) && hedefOrtalama - ortalama >= 60 -> "Hedefe günde ${Sure.kalan(hedefOrtalama - ortalama)} kaldı."
        else -> ""
    }

    /** Kalıp çizilen günlerde en uzun kesintisiz çizimin ortalaması (dakika); yoksa -1. Önceki dönem için [onceki]. */
    fun kesintisiz(onceki: Boolean): Int {
        val a = if (onceki) oncekiBas else bas
        val b = if (onceki) bas.minusDays(1) else son
        val l = k.goz.filterKeys { it in a..b }.values.map { it.enUzunKalip }.filter { it > 0 }
        return if (l.isEmpty()) -1 else l.sum() / l.size
    }
}

/** Raporda yerlerin toplanışı; bilgisayardaki Taniyici'den. */
object Yerler {
    private val HABERLESME = setOf("WhatsApp", "E-posta", "Gmail")
    private val TARAYICI = setOf("Chrome", "Edge", "Firefox", "Opera", "Brave", "Vivaldi", "Yandex", "Internet Explorer", "Chromium", "Tarayıcı")

    /** Siteleri "İnternet" başlığı altında toplar, çoktan aza. Tek site varsa başlıksız, kendi adıyla kalır. */
    fun internetle(l: List<YerSuresi>): List<YerSuresi> {
        fun internet(v: YerSuresi) = v.site && v.ad !in HABERLESME && !Tur.disi(v.tur)
        val alt = l.filter(::internet).sortedByDescending { it.saniye }
        if (alt.size < 2) return l
        val sn = alt.sumOf { it.saniye }
        val r = l.filterNot(::internet).toMutableList()
        val i = r.indexOfFirst { it.saniye < sn }
        r.add(if (i < 0) r.size else i, YerSuresi("İnternet", Tur.IS, false, sn, alt))
        return r
    }

    /** Ekranda yazacak ad: tarayıcının kendisi görünüyorsa boş sekmedir. */
    fun ad(v: YerSuresi) = if (v.site && v.ad in TARAYICI) "Boş sekme" else v.ad
}
