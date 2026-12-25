package com.modelist.app.ui

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.PathEffect
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.lerp
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.unit.dp
import com.modelist.cekirdek.Donem
import com.modelist.cekirdek.GozGunu
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Rapor
import com.modelist.cekirdek.Sure
import com.modelist.cekirdek.Tarih
import com.modelist.cekirdek.Tur
import com.modelist.cekirdek.YerSuresi
import com.modelist.cekirdek.Yerler
import com.modelist.cekirdek.Zincir
import com.modelist.cekirdek.donemler
import kotlinx.coroutines.launch
import java.time.LocalDate
import java.time.temporal.ChronoUnit

/** Günlük, haftalık ve aylık döküm; bilgisayardaki raporun aynısı. */
@Composable
fun RaporEkrani(k: Kayitlar, donem: Donem, gun: LocalDate?, donemSec: (Donem) -> Unit, gunAc: (LocalDate) -> Unit, digerAcik: Boolean = false, telefonGunu: LocalDate = LocalDate.now()) {
    val bugun = k.bugun ?: return
    val z = remember(k) { Zincir(k) }
    // "Diğer" açılmadıkça iş dışında ne yapıldığı görünmez; rapordan çıkınca kapanır
    var acik by remember { mutableStateOf(digerAcik) }
    Column(Modifier.fillMaxSize()) {
        Row(Modifier.padding(start = Kenar - 10.dp, top = 8.dp)) {
            for (d in Donem.entries) DonemAdi(when (d) { Donem.Gun -> "Gün"; Donem.Hafta -> "Hafta"; Donem.Ay -> "Ay" }, d == donem) { donemSec(d) }
        }
        key(donem, gun) {
            val liste = remember(k, donem) { donemler(k, z, donem) }
            val sayfalar = rememberPagerState(if (gun == null) liste.lastIndex else liste.indexOfLast { it <= gun }.coerceAtLeast(0)) { liste.size }
            val is_ = rememberCoroutineScope()
            val bas = liste[sayfalar.targetPage.coerceIn(liste.indices)]
            Row(Modifier.fillMaxWidth().padding(start = Kenar, end = Kenar - 10.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
                Yazi(
                    when (donem) {
                        Donem.Gun -> if (bas == telefonGunu) "Bugün" else Tarih.uzun(bas)
                        Donem.Hafta -> Tarih.aralik(bas, bas.plusDays(6))
                        Donem.Ay -> Tarih.ayYil(bas)
                    },
                    20, Modifier.weight(1f), kalin = true, satir = 1,
                )
                Oklar(sayfalar.targetPage > 0, sayfalar.targetPage < liste.lastIndex) { is_.launch { sayfalar.animateScrollToPage(sayfalar.targetPage + it) } }
            }
            HorizontalPager(sayfalar, Modifier.weight(1f), verticalAlignment = Alignment.Top) { s ->
                Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(horizontal = Kenar).padding(top = 8.dp, bottom = 20.dp)) {
                    val b = liste.getOrNull(s) ?: return@Column
                    if (donem == Donem.Gun) GunSayfasi(k, z, b, bugun, acik) { acik = it }
                    else DonemSayfasi(k, z, b, donem == Donem.Ay, bugun, acik, { acik = it }, gunAc)
                }
            }
        }
    }
}

@Composable
private fun DonemAdi(ad: String, secili: Boolean, sec: () -> Unit) {
    val c = Renk.vurgu
    Box(
        Modifier.clip(RoundedCornerShape(10.dp)).clickable(role = Role.Tab, onClick = sec).heightIn(min = 44.dp).padding(horizontal = 10.dp)
            .drawBehind { if (secili) drawLine(c, Offset(0f, size.height * 0.88f), Offset(size.width, size.height * 0.88f), 2.5.dp.toPx(), StrokeCap.Round) },
        Alignment.Center,
    ) { Yazi(ad, 16, renk = if (secili) Renk.vurgu else Renk.soluk, kalin = true) }
}

/** Dönemin tek cümlelik sonucu: rengi ve işareti ne olduğunu, yazısı ne kadar olduğunu söyler. */
@Composable
private fun Sonuc(baslik: String, metin: String, adim: String, renk: Color, zemin: Color, yaziRengi: Color, isaret: DrawScope.() -> Unit) = Row(
    Modifier.fillMaxWidth().clip(RoundedCornerShape(16.dp)).background(zemin).padding(14.dp),
) {
    Box(Modifier.size(38.dp).background(Renk.zemin, CircleShape), Alignment.Center) { Canvas(Modifier.size(24.dp)) { isaret() } }
    Column(Modifier.padding(start = 12.dp).align(Alignment.CenterVertically)) {
        Yazi(baslik, 19, renk = yaziRengi, kalin = true)
        Yazi(metin, 15)
        if (adim.isNotEmpty()) Yazi(adim, 15, kalin = true)
    }
}

// ---------------------------------------------------------------- gün
@Composable
private fun ColumnScope.GunSayfasi(k: Kayitlar, z: Zincir, gun: LocalDate, bugun: LocalDate, digerAcik: Boolean, digerAc: (Boolean) -> Unit) {
    val r = Renk
    val kayit = k.gunler[gun]
    val g = k.goz[gun]
    val sn = kayit?.saniye ?: 0
    val hedef = k.hedef(gun)
    val halka = z.halka(gun)
    val kacan = z.kacan(gun, bugun)
    val izinli = !halka && kayit?.izinli == true
    val c = if (halka) r.iyi else if (kacan) r.uyari else r.vurgu
    val baslik = when {
        halka -> "Halka kapandı"
        kacan -> "Halka açık kaldı"
        izinli -> "İzinli"
        sn == 0 && !z.zorunlu(gun) -> "İş günü değil"
        else -> "${Sure.kalan(maxOf(0, hedef - sn))} kaldı"
    }
    val metin = if (izinli && sn == 0) (if (gun < bugun) "O gün sayılmadı." else "Bugün sayılmıyor.") else "Kalıp ${Sure.uzun(sn)}" + if (izinli) "" else ", hedef ${Sure.uzun(hedef)}"
    Sonuc(baslik, metin, "", c, if (halka) r.iyiAcik else if (kacan) r.uyariAcik else r.oluk, if (halka || kacan) c else r.murekkep) {
        if (halka) tik(c, center, size.width * 0.9f, 2.8.dp.toPx())
        else {
            val b = Size(size.width * 0.84f, size.height * 0.84f)
            val yer = Offset(size.width * 0.08f, size.height * 0.08f)
            drawArc(r.oluk, 0f, 360f, false, yer, b, style = Stroke(4.dp.toPx()))
            drawArc(c, -90f, 360f * (sn.toFloat() / hedef).coerceIn(0f, 1f), false, yer, b, style = Stroke(4.dp.toPx()))
        }
    }

    if (g == null || g.parcalar.isEmpty()) {
        if (izinli && sn == 0) return
        Bosluk(16.dp)
        Yazi(if (gun == bugun) "Göz yeni açıldı, birazdan dolmaya başlar." else if (sn == 0) "Kayıt yok." else "O gün göz daha yoktu, yalnız kalıp süresi var.", 15, renk = r.soluk)
        return
    }
    Serit(k, gun, g, digerAcik)
    Bosluk(14.dp)
    Sayilar(
        Triple(Sure.uzun(sn), "kalıp", r.tur(Tur.KALIP)),
        Triple(Sure.uzun(g.toplam(Tur::isGibi)), "iş, internet", r.tur(Tur.IS)),
        Triple(Sure.uzun(g.toplam(Tur::disi)), "diğer", r.tur(Tur.DIGER)),
    )
    if (g.enUzunKalip > 0) Yazi("En uzun kesintisiz çizim ${Sure.uzun(g.enUzunKalip * 60)}.", 15, Modifier.padding(top = 12.dp), renk = r.soluk)
    YerListesi(k, null, gun, gun, digerAcik, digerAc)
}

/** Günün mezurası; parmak gezdikçe üstünde o saatte ne yapıldığı yazar. */
@Composable
private fun Serit(k: Kayitlar, gun: LocalDate, g: GozGunu, digerAcik: Boolean) {
    var dk by remember(gun) { mutableIntStateOf(-1) }
    val a = aralik(k, gun, g)
    Row(Modifier.fillMaxWidth().padding(top = 6.dp).heightIn(min = 40.dp), Arrangement.spacedBy(10.dp), Alignment.CenterVertically) {
        val p = if (dk < 0) null else g.an(dk)
        val gelis = k.gunler[gun]?.gelis ?: 0
        if (p != null) {
            Yazi("${Sure.saat(p.bas)}–${Sure.saat(p.son)}", 15, kalin = true, satir = 1)
            Nokta(Renk.tur(g.tur(p), if (digerAcik) Gorunum.Acik else Gorunum.Sade))
            Yazi(if (Tur.disi(g.tur(p)) && !digerAcik) "Diğer" else Yerler.ad(g.yerler[p.sira]), 15, Modifier.weight(1f), satir = 1)
        } else if (dk >= 0) {
            Yazi(Sure.saat(dk), 15, kalin = true)
            Yazi("Bilgisayar başında değildin", 15, Modifier.weight(1f), renk = Renk.soluk, satir = 1)
        } else if (gelis > 0) Yazi("${Sure.saatte(gelis)} başladın", 15, renk = Renk.soluk)
    }
    Mezura(g, a, if (digerAcik) Gorunum.Acik else Gorunum.Sade, boy = 72.dp, okunan = dk.takeIf { it >= 0 }, oku = { dk = it })
}

@Composable
private fun Sayilar(vararg l: Triple<String, String, Color?>) = Row(Modifier.fillMaxWidth()) {
    for ((sayi, ad, nokta) in l) Column(Modifier.weight(1f)) {
        Yazi(sayi, 18, kalin = true, satir = 1, sabit = true)
        Row(verticalAlignment = Alignment.CenterVertically) {
            if (nokta != null) { Nokta(nokta); Spacer(Modifier.width(6.dp)) }
            Yazi(ad, 14, renk = Renk.soluk, satir = 1)
        }
    }
}

// ---------------------------------------------------------------- hafta ve ay
@Composable
private fun DonemSayfasi(k: Kayitlar, z: Zincir, bas: LocalDate, aylik: Boolean, bugun: LocalDate, digerAcik: Boolean, digerAc: (Boolean) -> Unit, gunAc: (LocalDate) -> Unit) {
    val r = remember(k, bas, aylik) { Rapor(k, z, bas, aylik, bugun) }
    val c = r.renk()
    Sonuc(r.baslik, r.aciklama.replace("  ·  ", ", "), r.adim, c, r.zemin(), if (r.yon == 0) Renk.murekkep else c) { gidisOku(c, r.yon) }
    Cubuklar(k, z, r, bugun, gunAc)
    Bosluk(16.dp)
    Sayilar(
        Triple(if (r.toplam < 60) "0 sa" else Sure.uzun(r.toplam), "toplam", null),
        Triple(if (r.gunSayisi == 0) "–" else Sure.uzun(r.ortalama), "günde", null),
        Triple(if (r.isGunu == 0) "–" else "${r.halkaSayisi} / ${r.isGunu}", "halka", null),
    )
    Bosluk(12.dp)
    val n = if (r.ay || !r.suruyor) -1 else z.gereken(bugun)
    if (n >= 0) {
        val yeni = Sure.uzun(minOf(Zincir.EN_COK, k.hedefDk + Zincir.ADIM) * 60)
        Haber(if (n == 0) "Haftaya hedefin $yeni." else "$n halka daha, haftaya hedefin $yeni.", 1, if (n == 0) Renk.iyi else Renk.vurgu, if (n == 0) Renk.iyi else Renk.murekkep)
    }
    val o1 = remember(r) { r.kesintisiz(false) }
    val o0 = remember(r) { r.kesintisiz(true) }
    if (o1 > 0) {
        val yon = if (o0 < 0) 0 else if (o1 >= o0 * 1.1) 1 else if (o1 <= o0 * 0.9) -1 else 0
        val y = if (yon > 0) Renk.iyi else if (yon < 0) Renk.uyari else Renk.soluk
        Haber("Kesintisiz çizim ${Sure.uzun(o1 * 60)}" + if (o0 > 0) ", ${r.oncekiAdi} ${Sure.uzun(o0 * 60)}" else "", yon, y, if (yon == 0) Renk.murekkep else y)
    }
    YerListesi(k, r, r.bas, r.son, digerAcik, digerAc)
}

@Composable
private fun Haber(metin: String, yon: Int, isaret: Color, renk: Color) = Row(Modifier.heightIn(min = 28.dp), Arrangement.spacedBy(10.dp), Alignment.CenterVertically) {
    GidisOku(isaret, yon, 16.dp)
    Yazi(metin, 15, renk = renk, kalin = true)
}

/** Gün gün süre. Dokununca o günün süresi okunur, oradan güne geçilir. */
@Composable
private fun Cubuklar(k: Kayitlar, z: Zincir, r: Rapor, bugun: LocalDate, gunAc: (LocalDate) -> Unit) {
    val n = (ChronoUnit.DAYS.between(r.bas, r.son) + 1).toInt()
    var secili by remember(r.bas) { mutableIntStateOf(-1) }
    val renk = Renk
    val o = rememberTextMeasurer()
    Row(Modifier.fillMaxWidth().padding(top = 8.dp).height(44.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
        if (secili >= 0) {
            val g = r.bas.plusDays(secili.toLong())
            Row(Modifier.weight(1f), Arrangement.spacedBy(10.dp)) {
                Yazi(Tarih.uzun(g), 15, kalin = true, satir = 1)
                Yazi(k.saniye(g).let { if (it > 0) Sure.uzun(it) else if (g > bugun) "" else "yok" }, 15, satir = 1)
            }
            if (g <= bugun) Bag("Günü aç") { gunAc(g) }
        } else Row(verticalAlignment = Alignment.CenterVertically) {
            Canvas(Modifier.width(22.dp).height(2.dp)) { hedefCizgisi(renk.silik, center.y, size.width) }
            Yazi("hedef ${Sure.uzun(r.hedefOrtalama)}", 14, Modifier.padding(start = 8.dp), renk = renk.soluk)
        }
    }
    Canvas(Modifier.fillMaxWidth().height(168.dp).gezdir { secili = (it * n).toInt() }) {
        val taban = size.height - 22.dp.toPx()
        val ic = taban - if (r.ay) 4.dp.toPx() else 20.dp.toPx()
        val en = (0 until n).maxOf { k.saniye(r.bas.plusDays(it.toLong())) }.coerceAtLeast((r.hedefOrtalama * 1.15).toInt()).toFloat()
        val adim = size.width / n
        val bw = if (r.ay) adim - 3.dp.toPx() else 32.dp.toPx()
        hedefCizgisi(renk.silik, taban - ic * r.hedefOrtalama / en, size.width)
        for (i in 0 until n) {
            val g = r.bas.plusDays(i.toLong())
            val sn = k.saniye(g)
            val x = i * adim + (adim - bw) / 2
            val halka = z.halka(g)
            val soluk = if (secili >= 0 && secili != i) 0.45f else 1f
            if (sn > 0) {
                val h = maxOf(4.dp.toPx(), ic * sn / en)
                val kose = CornerRadius(minOf(7.dp.toPx(), bw / 3))
                drawRoundRect(if (halka) renk.dolgu else renk.orta, Offset(x, taban - h), Size(bw, h), kose, alpha = soluk)
                if (!r.ay) yazi(o, Sure.kisa(sn), 13.dp, if (halka) renk.ortaYazi else renk.soluk, x + bw / 2, taban - h - 19.dp.toPx(), true, arka = renk.zemin)
            } else drawRoundRect(if (z.kacan(g, bugun)) renk.silik else renk.oluk, Offset(x, taban - 4.dp.toPx()), Size(bw, 4.dp.toPx()), CornerRadius(2.dp.toPx()), alpha = soluk)
            val ad = if (!r.ay) Tarih.GUN_KISA[i] else if (g.dayOfMonth == 1 || g.dayOfMonth % 5 == 0) "${g.dayOfMonth}" else ""
            if (ad.isNotEmpty()) yazi(o, ad, 13.dp, if (g == bugun || secili == i) renk.murekkep else renk.soluk, x + bw / 2, taban + 4.dp.toPx(), g == bugun || secili == i)
        }
    }
}

private fun DrawScope.hedefCizgisi(renk: Color, y: Float, en: Float) =
    drawLine(renk, Offset(0f, y), Offset(en, y), 1.4.dp.toPx(), pathEffect = PathEffect.dashPathEffect(floatArrayOf(5.dp.toPx(), 4.dp.toPx())))

// ---------------------------------------------------------------- yerler
private const val EN_COK = 20
private const val SITE_EN_COK = 8

/** Gözün gördükleri. Siteler "İnternet"in altında adıyla durur; sosyal medya ve oyun "Diğer"de toplanır, basınca açılır. */
@Composable
private fun YerListesi(k: Kayitlar, r: Rapor?, bas: LocalDate, son: LocalDate, digerAcik: Boolean, digerAc: (Boolean) -> Unit) {
    val hepsi = remember(k, bas, son) { k.topla(bas, son) }
    if (hepsi.none { it.saniye >= 60 }) return
    val isler = Yerler.internetle(hepsi.filterNot { Tur.disi(it.tur) })
    val diger = hepsi.filter { Tur.disi(it.tur) }
    val ds = diger.sumOf { it.saniye }
    val en = maxOf(isler.maxOfOrNull { it.saniye } ?: 0, ds, 1)

    Row(Modifier.fillMaxWidth().padding(top = 22.dp, bottom = 8.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
        Yazi("Bilgisayarda", 17, kalin = true)
        Yazi(Sure.uzun(hepsi.sumOf { it.saniye }), 15, renk = Renk.soluk)
    }
    Liste(isler, en)
    if (ds < 60) return
    YerSatiri("Diğer", ds, ds.toFloat() / en, Renk.digerRengi, lerp(Renk.oluk, Renk.zemin, 0.45f), acik = digerAcik) { digerAc(!digerAcik) }
    if (digerAcik) Diger(k, r, bas, son, diger, ds)
}

@Composable
private fun Liste(l: List<YerSuresi>, en: Int) {
    val gorunen = l.filter { it.saniye >= 60 }
    for (y in gorunen.take(EN_COK)) {
        val zemin = when { y.tur == Tur.KALIP -> Renk.acik; Tur.disi(y.tur) -> Renk.uyariAcik; else -> Renk.oluk }
        YerSatiri(Yerler.ad(y), y.saniye, y.saniye.toFloat() / en, Renk.tur(y.tur, Gorunum.Acik), zemin, y.tur == Tur.KALIP, Tur.disi(y.tur))
        y.alt?.let { Siteler(it) }
    }
    val kalan = gorunen.drop(EN_COK).sumOf { it.saniye }
    if (kalan >= 60) YerSatiri("Kalan işler", kalan, 0f, Color.Transparent, Color.Transparent)
}

@Composable
private fun YerSatiri(ad: String, sn: Int, oran: Float, nokta: Color, zemin: Color, kalin: Boolean = false, uyari: Boolean = false, acik: Boolean? = null, bas: (() -> Unit)? = null) = Row(
    Modifier.fillMaxWidth().padding(bottom = 4.dp).clip(RoundedCornerShape(9.dp)).then(if (bas == null) Modifier else Modifier.clickable(role = Role.Button, onClick = bas))
        .drawBehind { drawRoundRect(zemin, size = Size(maxOf(12.dp.toPx(), size.width * oran.coerceIn(0f, 1f)), size.height), cornerRadius = CornerRadius(9.dp.toPx())) }
        .heightIn(min = 38.dp).padding(horizontal = 13.dp),
    verticalAlignment = Alignment.CenterVertically,
) {
    Nokta(nokta)
    Yazi(ad, 15, Modifier.padding(start = 11.dp).then(if (acik == null) Modifier.weight(1f) else Modifier), kalin = kalin, satir = 1)
    if (acik != null) {
        val c = Renk.soluk
        Canvas(Modifier.padding(start = 8.dp).size(14.dp)) { if (acik) acilirOk(c, false) else ok(c, true, 1.8.dp) }
        Spacer(Modifier.weight(1f))
    }
    Yazi(Sure.uzun(sn), 15, renk = if (uyari) Renk.uyari else Renk.murekkep, kalin = true, satir = 1)
}

/** "İnternet"in altı: hangi sitede ne kadar kalındı. Kısa bakılanlar da görünür. */
@Composable
private fun Siteler(l: List<YerSuresi>) {
    var hepsi by remember { mutableStateOf(false) }
    val gorunen = l.filter { it.saniye >= 10 }
    val ilk = if (hepsi || gorunen.size <= SITE_EN_COK + 1) gorunen else gorunen.take(SITE_EN_COK)
    val cizgi = Renk.silik
    val h = 32.dp
    Column(
        Modifier.fillMaxWidth().padding(bottom = 6.dp).drawBehind {
            val x = 17.dp.toPx()
            val k = 1.dp.toPx()
            drawLine(cizgi, Offset(x, -4.dp.toPx()), Offset(x, h.toPx() * (ilk.size - 0.5f)), k)
            for (i in ilk.indices) drawLine(cizgi, Offset(x, h.toPx() * (i + 0.5f)), Offset(x + 9.dp.toPx(), h.toPx() * (i + 0.5f)), k)
        },
    ) {
        for (y in ilk) Row(Modifier.fillMaxWidth().height(h).padding(start = 32.dp, end = 13.dp), verticalAlignment = Alignment.CenterVertically) {
            Yazi(Yerler.ad(y), 15, Modifier.weight(1f), satir = 1)
            Yazi(Sure.saniyeli(y.saniye), 15, renk = Renk.soluk, satir = 1)
        }
        if (ilk.size < gorunen.size) Bag("${gorunen.size - ilk.size} site daha", Modifier.padding(start = 24.dp), boy = 14) { hepsi = true }
    }
}

/** Yalnız "Diğer" açılınca görünen kısım: nerede ne kadar, öncekine göre nasıl, göz kaç kez çıktı. */
@Composable
private fun Diger(k: Kayitlar, r: Rapor?, bas: LocalDate, son: LocalDate, l: List<YerSuresi>, ds: Int) {
    Liste(l, l[0].saniye * 2)
    if (r != null) {
        val os = r.bas.minusDays(1)
        val gun = maxOf(1, k.gozGunu(r.bas, r.son))
        val oGun = k.gozGunu(r.oncekiBas, os)
        val simdi = ds / gun
        val once = if (oGun == 0) -1 else k.topla(r.oncekiBas, os).filter { Tur.disi(it.tur) }.sumOf { it.saniye } / oGun
        val yon = if (once < 0) 0 else if (simdi <= once * 0.9) -1 else if (simdi >= once * 1.1) 1 else 0
        val c = if (yon < 0) Renk.iyi else if (yon > 0) Renk.uyari else Renk.soluk
        Box(Modifier.padding(start = 9.dp, top = 4.dp)) { Haber("Günde ${Sure.uzun(simdi)}" + if (once >= 60) ", ${r.oncekiAdi} ${Sure.uzun(once)}" else "", yon, c, if (yon == 0) Renk.murekkep else c) }
    }
    val kez = k.gozSayisi(bas, son)
    if (kez > 0) Row(Modifier.padding(start = 8.dp).heightIn(min = 28.dp), Arrangement.spacedBy(9.dp), Alignment.CenterVertically) {
        val c = Renk.soluk
        Canvas(Modifier.size(18.dp)) { goz(c) }
        Yazi("Göz $kez kez çıktı", 15)
    }
}
