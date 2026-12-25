package com.modelist.cekirdek

import java.time.LocalDate
import java.time.LocalDateTime

/** Bugün ekranında halkanın altındaki yazı; bilgisayardaki BugunSayfa ile aynı sıra ve sözler. */
class Durum(val baslik: String, val metin: String, val onem: Onem) {
    enum class Onem { Kalip, Duz, Sonuk, Uyari }
}

/** Bugünün ekranda görünen hâli. [simdi] telefonun saati, [sn] o ana kadar kalıpta geçen süre. */
class BugunHali(private val k: Kayitlar, val bugun: LocalDate, val sn: Int, private val simdi: LocalDateTime) {
    val hedef = k.hedef(bugun)
    /** Süre paketler arasında da ilerler; hedefi geçince halka kapanmıştır. */
    val kapandi = sn > 0 && sn >= hedef
    val z = Zincir(k, if (kapandi) bugun else null)
    val kalan = maxOf(0, hedef - sn)

    /** Halkanın ortasındaki süre. */
    val halkaAlti = when {
        kapandi -> "halka tamam"
        sn == 0 -> "hedef ${Sure.uzun(hedef)}"
        else -> "${Sure.kalan(kalan)} kaldı"
    }
    val fazla = if (kapandi && sn - hedef >= 60) "+${Sure.uzun(sn - hedef)}" else ""

    /** Bilgisayar şu an konuşuyorken. */
    fun canli(kalipta: Boolean): Durum {
        val halkaya = if (kapandi) "" else "Halkaya ${Sure.kalan(kalan)} var."
        // Şimdi sürerse halkanın kapanacağı saat (öğle arası düşülmez, bir tahmindir)
        val b = simdi.plusSeconds(kalan.toLong())
        val dk = b.hour * 60 + b.minute
        val kapanir = if (!kapandi && b.toLocalDate() == bugun && dk < k.isSonu) "alka ${Sure.saatte(dk)} kapanır." else ""
        val an = simdi.hour * 60 + simdi.minute
        return when {
            kalipta -> Durum("Kalıptasın", if (kapanir.isNotEmpty()) "H$kapanir" else halkaya, Durum.Onem.Kalip)
            !z.zorunlu(bugun) -> Durum("Bugün iş günü değil.", "Çizersen o da halka olur.", Durum.Onem.Duz)
            an >= k.ogle && an < k.ogle + OGLE_DK -> Durum("Öğle arası", halkaya, Durum.Onem.Sonuk)
            an >= k.isSonu -> Durum("İş bitti", if (kapandi) "Eline sağlık." else halkaya, Durum.Onem.Sonuk)
            kapandi -> Durum("Bugünkü kalıp tamam", "Göz yine seni izliyor.", Durum.Onem.Kalip)
            sn > 0 -> Durum("Kalıpta değilsin", if (kapanir.isNotEmpty()) "Şimdi dönersen h$kapanir" else halkaya, Durum.Onem.Duz)
            z.tehlikede(bugun) -> Durum("Dün halka açık kaldı.", "Bugün kapatırsan zincir kopmaz.", Durum.Onem.Uyari)
            z.say(bugun) == 0 && k.toplamSaniye > 0 -> Durum("Zincir kırıldı. Olur.", "Çizdiğin ${Sure.toplam(k.toplamSaniye)} duruyor. Bugün yeni zincir.", Durum.Onem.Duz)
            else -> Durum("Otur, ilk çizgiyi çek.", "Gerisi gelir.", Durum.Onem.Duz)
        }
    }

    /** Bilgisayardan şu an haber yokken: elde ne zamanın bilgisi olduğu ve nedeni. */
    fun eski(hat: Hat?): Durum = Durum(
        "Son bilgi ${Tarih.ne(k.an!!, simdi)}",
        when (hat) {
            null -> "Bilgisayara bağlı değil."
            Hat.Baglaniyor, Hat.Canli -> "Bilgisayara soruluyor."
            Hat.CevapYok -> if (k.kapandi) "Bilgisayardaki Modelist kapandı." else "Bilgisayar kapalı ya da internete bağlı değil."
            Hat.InternetYok -> "Telefonda internet yok."
        },
        Durum.Onem.Sonuk,
    )

    private companion object { const val OGLE_DK = 30 }
}

/** Telefonda işaretlenen izni bilgisayarın öğrenip öğrenmediği; öğrendiyse boş. */
fun izinHaberi(k: Kayitlar, gun: LocalDate, hat: Hat?) = when {
    gun !in k.bekleyen -> ""
    hat == null -> "Bilgisayara bağlı değil, bağlanınca iletilecek."
    !k.izinBilir -> "Bilgisayardaki Modelist'i de güncelle, izni o zaman öğrenir."
    k.izinGitti == 0L -> if (hat == Hat.InternetYok) "Telefona internet gelince bilgisayara iletilecek." else "Bilgisayara iletiliyor."
    hat == Hat.Canli || hat == Hat.Baglaniyor -> "Bilgisayara iletiliyor."
    else -> "Bilgisayar açılınca o da öğrenecek."
}

/** İzinli günde halkanın altındaki yazı. */
fun izinDurumu(k: Kayitlar, gun: LocalDate, hat: Hat?) = Durum(
    "İşe dönüş ${Tarih.uzun(Izinler(k, Zincir(k)).donus(gun))}",
    izinHaberi(k, gun, hat).ifEmpty { "Bilgisayar da biliyor, bugün saymıyor." },
    Durum.Onem.Duz,
)

/** Tarih yazıları. */
object Tarih {
    val AYLAR = listOf("Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık")
    val GUNLER = listOf("Pazartesi", "Salı", "Çarşamba", "Perşembe", "Cuma", "Cumartesi", "Pazar")
    val GUN_KISA = listOf("Pt", "Sa", "Ça", "Pe", "Cu", "Ct", "Pz")

    fun ay(t: LocalDate) = AYLAR[t.monthValue - 1]
    fun gunAy(t: LocalDate) = "${t.dayOfMonth} ${ay(t)}"
    fun uzun(t: LocalDate) = "${gunAy(t)} ${GUNLER[t.dayOfWeek.value - 1]}"
    fun ayYil(t: LocalDate) = "${ay(t)} ${t.year}"

    /** "14:20", "dün 17:58", "18 Aralık 17:58" */
    fun ne(t: LocalDateTime, simdi: LocalDateTime): String {
        val saat = Sure.saat(t.hour * 60 + t.minute)
        return when (t.toLocalDate()) {
            simdi.toLocalDate() -> saat
            simdi.toLocalDate().minusDays(1) -> "dün $saat"
            else -> "${gunAy(t.toLocalDate())} $saat"
        }
    }

    /** "21–27 Aralık", "28 Ara – 3 Oca" */
    fun aralik(a: LocalDate, b: LocalDate) =
        if (a.month == b.month) "${a.dayOfMonth}–${gunAy(b)}" else "${a.dayOfMonth} ${ay(a).take(3)} – ${b.dayOfMonth} ${ay(b).take(3)}"
}
