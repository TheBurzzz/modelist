package com.modelist.cekirdek

import java.time.LocalDate
import java.time.LocalDateTime

/** Bir yerde geçen sürenin türü; bilgisayardaki Tur ile aynı harfler. */
object Tur {
    const val KALIP = 'K'
    const val IS = 'I'
    const val OYALANMA = 'O'
    const val OYUN = 'X'
    const val GEZINME = 'G'
    const val DIGER = 'D'

    /** Raporda "Diğer" altında toplanan. */
    fun disi(t: Char) = t == OYALANMA || t == OYUN || t == DIGER

    /** Raporda "iş, internet" sayılan. */
    fun isGibi(t: Char) = t == IS || t == GEZINME
}

/** Bir program ya da sitede geçen süre. [alt]: "İnternet" başlığının altındaki siteler. */
data class YerSuresi(val ad: String, val tur: Char, val site: Boolean, val saniye: Int, val alt: List<YerSuresi>? = null)

/** Günün şeridinde bir parça: [bas] dahil, [son] hariç, dakika. */
data class Parca(val bas: Int, val son: Int, val sira: Int)

/** Gözün bir günde gördükleri. */
class GozGunu(val yerler: List<YerSuresi>, dakikalar: IntArray) {
    val parcalar: List<Parca> = buildList {
        var i = 0
        while (i < dakikalar.size) {
            val s = dakikalar[i]
            if (s < 0) { i++; continue }
            var j = i + 1
            while (j < dakikalar.size && dakikalar[j] == s) j++
            add(Parca(i, j, s))
            i = j
        }
    }

    fun tur(p: Parca) = yerler[p.sira].tur
    fun toplam(uyar: (Char) -> Boolean) = yerler.filter { uyar(it.tur) }.sumOf { it.saniye }

    /** O dakikada görülen; başında kimse yoksa null. */
    fun an(dakika: Int): Parca? = parcalar.firstOrNull { dakika >= it.bas && dakika < it.son }

    /** En uzun kesintisiz kalıp (dakika). İki dakikaya kadar başka işe bakmak bozmaz, oyalanmak bozar. */
    val enUzunKalip: Int by lazy {
        var en = 0
        var bas = -1
        var son = -1
        for (p in parcalar) {
            val t = tur(p)
            if (t == Tur.KALIP) {
                if (bas < 0 || p.bas - son > 3) bas = p.bas
                son = p.son - 1
                en = maxOf(en, son - bas + 1)
            } else if (t == Tur.OYALANMA || t == Tur.OYUN) bas = -1
        }
        en
    }
}

/** Bir günün kaydı. [gelis]: bilgisayara ilk dokunulan dakika, 0 ise o gün işte değil. [izinli]: işte değildi ya da olmayacak. */
data class Gun(val saniye: Int, val hedef: Int, val izinli: Boolean, val gelis: Int, val gozSayisi: Int)

/**
 * Telefondaki bütün kayıtlar. Bilgisayardan gelen paketle aynı satırlardan oluşur ve öyle saklanır; değişmez,
 * her paketten yenisi çıkar. [bekleyen]: telefonda işaretlenen, bilgisayarın daha bilmediği izinler; ekranda hemen görünür.
 */
class Kayitlar private constructor(
    private val ayarlar: List<String>,
    private val gunSatirlari: java.util.SortedMap<LocalDate, List<String>>,
    private val durum: Map<String, String>,
    val bekleyen: Map<LocalDate, Izin> = emptyMap(),
) {
    // --- bilgisayarın paketi hazırladığı andaki durum
    /** Bilgisayarın saatiyle; hiç kayıt gelmediyse null. */
    val an: LocalDateTime? = durum["an"]?.let { runCatching { LocalDateTime.parse(it) }.getOrNull() }
    /** Kalıp o an sayılıyordu. */
    val kalipta = durum["kalipta"] == "1"
    /** Paket, bilgisayardaki program kapanırken gönderildi. */
    val kapandi = durum["kapandi"] == "1"
    /** O gün kalıpta geçen süre, bilgisayarın ekranında göründüğü hâliyle. */
    val sn = if (an != null && bekleyen[an.toLocalDate()]?.durum == Izin.KAYIT_SILINDI) 0 else durum["sn"]?.toIntOrNull() ?: 0
    /** Bu günden öncesi eksiksiz; null: baştan istenmeli. */
    val tamGun: LocalDate? = durum["tamgun"]?.let(::tarih)
    /** Son paketin sunucudaki zamanı (unix saniye) ve numarası. */
    val zaman = durum["zaman"]?.toLongOrNull() ?: 0L
    val mesaj = durum["mesaj"].orEmpty()
    /** Bilgisayardaki sürüm izin işaretlerini anlıyor (3.5.0 ve sonrası). */
    val izinBilir = durum["bilir"]?.split(',')?.contains("izin") == true
    /** [bekleyen] sunucuya en son ne zaman ulaştı (unix saniye); 0: daha ulaşmadı. */
    val izinGitti = durum["izingitti"]?.toLongOrNull() ?: 0L

    // --- ayarlar
    private fun ayar(ad: String) = ayarlar.firstOrNull { it.startsWith("$ad=") }?.substringAfter('=')
    val hedefDk = ayar("hedefdk")?.toIntOrNull() ?: 120
    val otoHedef = ayar("otohedef") != "0"
    val ogle = dakika(ayar("ogle")) ?: (12 * 60)
    val isSonu = dakika(ayar("issonu")) ?: (18 * 60)
    val cumartesi = ayar("cumartesi") == "1"
    val gelisBasi: LocalDate? = ayar("gelisbasi")?.let(::tarih)
    val sonGun: LocalDate? = ayar("songun")?.let(::tarih)

    val gunler: Map<LocalDate, Gun>
    val goz: Map<LocalDate, GozGunu>
    /** İlk çizilen gün. */
    val ilk: LocalDate?

    init {
        val turler = ayarlar.filter { it.startsWith("tur=") && it.length > 6 && it[5] == '|' }.associate { it.substring(6) to it[4] }
        val g = LinkedHashMap<LocalDate, Gun>()
        val z = LinkedHashMap<LocalDate, GozGunu>()
        for ((t, satirlar) in if (bekleyen.isEmpty()) gunSatirlari else java.util.TreeMap(gunSatirlari).also { s -> bekleyen.values.forEach { isaretle(s, it, hedefDk * 60) } }) {
            var gun: Gun? = null
            var kez = 0
            val yerler = ArrayList<YerSuresi>()
            var dakikalar: IntArray? = null
            for (s in satirlar) {
                val v = s.substringAfter('=').substringAfter('|')
                when (s.substringBefore('=')) {
                    "gun" -> v.split('|').let { p ->
                        if (p.size >= 3) gun = Gun((p[0].toIntOrNull() ?: 0).coerceIn(0, 86400), p[1].toIntOrNull() ?: 0, p[2] == "1", p.getOrNull(3)?.toIntOrNull() ?: 0, 0)
                    }
                    "gozsayi" -> kez = v.toIntOrNull() ?: 0
                    "yer" -> v.split('|', limit = 4).let { p ->
                        if (p.size == 4 && p[0].length == 1) yerler += YerSuresi(p[3], turler[p[3]] ?: p[0][0], p[1] == "s", (p[2].toIntOrNull() ?: 0).coerceIn(0, 86400))
                    }
                    "serit" -> dakikalar = IntArray(1440) { -1 }.also { d ->
                        for (parca in v.split(',')) {
                            val a = parca.indexOf('+')
                            val b = parca.indexOf(':')
                            if (a <= 0 || b <= a) continue
                            val bas = parca.substring(0, a).toIntOrNull() ?: continue
                            val uz = parca.substring(a + 1, b).toIntOrNull() ?: continue
                            val sira = parca.substring(b + 1).toIntOrNull() ?: continue
                            if (sira in yerler.indices) for (i in maxOf(0, bas) until minOf(1440, bas + uz)) d[i] = sira
                        }
                    }
                }
            }
            if (gun != null || kez > 0) g[t] = (gun ?: Gun(0, hedefDk * 60, false, 0, 0)).copy(gozSayisi = kez)
            if (yerler.isNotEmpty()) z[t] = GozGunu(yerler, dakikalar ?: IntArray(0))
        }
        gunler = g
        goz = z
        ilk = g.entries.firstOrNull { it.value.saniye > 0 }?.key
    }

    val bos get() = an == null

    /** Kayıtların ait olduğu gün: bilgisayarın son gördüğü. Hesaplar ona göredir ki bilgisayar kapalı kaldıkça günler boşa sayılmasın. */
    val bugun: LocalDate? get() = an?.toLocalDate()
    val toplamSaniye: Int by lazy { gunler.values.sumOf { it.saniye } }

    fun saniye(t: LocalDate) = gunler[t]?.saniye ?: 0
    fun izinli(t: LocalDate) = gunler[t]?.izinli == true
    fun hedef(t: LocalDate) = gunler[t]?.hedef?.takeIf { it > 0 } ?: (hedefDk * 60)

    /** Bir dönemde yerler, çoktan aza. */
    fun topla(bas: LocalDate, son: LocalDate): List<YerSuresi> {
        val d = LinkedHashMap<String, YerSuresi>()
        for ((t, g) in goz) {
            if (t < bas || t > son) continue
            for (y in g.yerler) {
                if (y.saniye <= 0) continue
                val k = (if (y.site) "s" else "p") + y.ad
                d[k] = YerSuresi(y.ad, y.tur, y.site, y.saniye + (d[k]?.saniye ?: 0))
            }
        }
        return d.values.sortedByDescending { it.saniye }
    }

    /** Gözün baktığı gün sayısı. */
    fun gozGunu(bas: LocalDate, son: LocalDate) = goz.count { (t, g) -> t in bas..son && g.yerler.any { it.saniye > 0 } }

    /** Gözün kaç kez çıktığı. */
    fun gozSayisi(bas: LocalDate, son: LocalDate) = gunler.filterKeys { it in bas..son }.values.sumOf { it.gozSayisi }

    // ---------------------------------------------------------------- saklama ve birleştirme
    fun yaz(): String = buildString {
        durum.forEach { (k, v) -> append(k).append('=').append(v).append('\n') }
        ayarlar.forEach { append(it).append('\n') }
        bekleyen.values.forEach { append("bekleyen=").append(it.yaz()).append('\n') }
        gunSatirlari.values.forEach { l -> l.forEach { append(it).append('\n') } }
        append("son=tamam\n")
    }

    /**
     * Bilgisayardan gelen paketi ekler: paketin başladığı günden sonrası onunkiyle değişir. Paket değilse ya da yarımsa null.
     * [mesaj] ve [zaman]: sunucudaki numarası ve zamanı; elindekinden eski paket hiçbir şeyi değiştirmez.
     */
    fun birlestir(paket: String, mesaj: String, zaman: Long): Kayitlar? {
        val s = satirlar(paket)
        if (s.firstOrNull() != "paket=1" || s.lastOrNull() != "son=tamam") return null
        if (zaman < this.zaman) return this
        val yeni = oku(paket)
        val bas = tarih(s.firstOrNull { it.startsWith("bas=") }?.substring(4) ?: return null) ?: return null
        val bugun = yeni.an?.toLocalDate() ?: return null
        val g = java.util.TreeMap(gunSatirlari.headMap(bas))
        g.putAll(yeni.gunSatirlari)
        // İzin değişiklikleri paketin başladığı günden öncesi için de gelir
        val izinler = izinler(yeni.ayarlar)
        izinler.values.forEach { if (it.gun < bas) isaretle(g, it, yeni.hedefDk * 60) }
        val b = bekleyen.filterValues { p -> izinler[p.gun].let { it == null || it.an < p.an } }
        // Arada görülmemiş gün kalmadıysa bugünden öncesi artık tamam
        val tam = if (bas.year <= 1 || (tamGun != null && bas <= tamGun)) bugun else tamGun
        val d = yeni.durum.filterKeys { it in ANLIK } + mapOf("mesaj" to mesaj, "zaman" to zaman.toString()) +
            (if (tam != null) mapOf("tamgun" to tam.toString()) else emptyMap()) + (if (b == bekleyen) durum.filterKeys { it == "izingitti" } else emptyMap())
        return Kayitlar(yeni.ayarlar, g, d, b)
    }

    /** Kayıtlar durur ama bir dahaki sefere hepsi yeniden istenir. */
    fun bastan() = Kayitlar(ayarlar, gunSatirlari, durum - setOf("tamgun", "zaman", "mesaj", "izingitti"), bekleyen)

    // ---------------------------------------------------------------- izin
    /** Telefonda işaretlenen izin ([Izin.YOK] kaldırır). Bilgisayar öğrenene kadar bekleyenler arasında durur. */
    fun izinle(gun: LocalDate, izin: Int, simdi: LocalDateTime): Kayitlar {
        val son = listOfNotNull(izinler(ayarlar)[gun]?.an, bekleyen[gun]?.an).maxOrNull()
        return Kayitlar(ayarlar, gunSatirlari, durum - "izingitti", (bekleyen + (gun to Izin(gun, izin, Izin.an(simdi, son)))).toSortedMap())
    }

    /** [gonderilen] bekleyenler sunucuya ulaştı; arada yenisi işaretlendiyse değişmez. */
    fun izinUlasti(gonderilen: Map<LocalDate, Izin>, saniye: Long) =
        if (gonderilen != bekleyen) this else Kayitlar(ayarlar, gunSatirlari, durum + ("izingitti" to "$saniye"), bekleyen)

    companion object {
        val BOS = Kayitlar(emptyList(), java.util.TreeMap(), emptyMap())
        private val AYARLAR = setOf("hedefdk", "otohedef", "hedefonceki", "ogle", "issonu", "cumartesi", "tur", "gelisbasi", "songun", "izin")
        private val GUNLUK = setOf("gun", "gozsayi", "yer", "serit")
        private val ANLIK = setOf("an", "kalipta", "kapandi", "sn", "bilir")
        private val DURUM = ANLIK + setOf("tamgun", "zaman", "mesaj", "izingitti")

        /** Bilgisayarın bildirdiği son izin değişiklikleri. */
        private fun izinler(ayarlar: List<String>) = ayarlar.filter { it.startsWith("izin=") }.mapNotNull { Izin.oku(it.substring(5)) }.associateBy { it.gun }

        /** İzin işaretini günün satırlarına geçirir. */
        private fun isaretle(g: java.util.SortedMap<LocalDate, List<String>>, i: Izin, hedef: Int) {
            val eski = g[i.gun].orEmpty().filter { i.durum != Izin.KAYIT_SILINDI }
            val p = eski.firstOrNull { it.startsWith("gun=") }?.split('|') ?: listOf("gun=${i.gun}", "0", "$hedef", "0")
            val gun = (p.take(3) + (if (i.izinli) "1" else "0") + p.drop(4)).joinToString("|")
            val kalan = eski.filterNot { it.startsWith("gun=") }
            // İzni kalkan günde başka bir şey yoksa gün de kalkar
            if (!i.izinli && kalan.isEmpty() && p[1] == "0" && p.size < 5) g.remove(i.gun) else g[i.gun] = listOf(gun) + kalan
        }

        private fun satirlar(s: String) = s.split('\n').map { it.trimEnd('\r') }.filter { it.isNotEmpty() }
        fun tarih(s: String): LocalDate? = runCatching { LocalDate.parse(s) }.getOrNull()
        private fun dakika(s: String?): Int? = s?.split(':')?.takeIf { it.size == 2 }?.let { (a, b) -> (a.toIntOrNull() ?: return null) * 60 + (b.toIntOrNull() ?: return null) }

        /** Bilgisayarın "bağlantı kaldırıldı" haberi. */
        fun kaldirildi(paket: String) = satirlar(paket).let { it.firstOrNull() == "paket=1" && "kaldir=1" in it }

        fun oku(metin: String): Kayitlar {
            val a = ArrayList<String>()
            val g = java.util.TreeMap<LocalDate, List<String>>()
            val d = LinkedHashMap<String, String>()
            val b = java.util.TreeMap<LocalDate, Izin>()
            for (s in satirlar(metin)) {
                when (val k = s.substringBefore('=')) {
                    in AYARLAR -> a += s
                    in DURUM -> d[k] = s.substringAfter('=')
                    "bekleyen" -> Izin.oku(s.substringAfter('='))?.let { b[it.gun] = it }
                    in GUNLUK -> tarih(s.substringAfter('=').substringBefore('|'))?.let { t -> (g.getOrPut(t) { ArrayList() } as ArrayList<String>).add(s) }
                }
            }
            return Kayitlar(a, g, d, b)
        }
    }
}
