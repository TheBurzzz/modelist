package com.modelist.app.ui

import androidx.activity.compose.BackHandler
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.BoxWithConstraints
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.saveable.rememberSaveable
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
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.lerp
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.coerceIn
import androidx.compose.ui.unit.dp
import com.modelist.cekirdek.Hat
import com.modelist.cekirdek.Izin
import com.modelist.cekirdek.Izinler
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Rapor
import com.modelist.cekirdek.Sure
import com.modelist.cekirdek.Tarih
import com.modelist.cekirdek.Zincir
import com.modelist.cekirdek.ayBasi
import com.modelist.cekirdek.izinHaberi
import kotlinx.coroutines.launch
import java.time.DayOfWeek
import java.time.LocalDate
import java.time.temporal.ChronoUnit

/**
 * Hangi gün kaç saat çizildi. Kapanan günler birbirine bağlı görünür. Üstteki yazıya basınca yıl açılır. İzin günleri de
 * buradan, önceden işaretlenir. [telefonGunu]: bilgisayar kapalıyken kayıtların günü (k.bugun) geride kalmış olabilir.
 */
@Composable
fun TakvimEkrani(k: Kayitlar, hat: Hat?, telefonGunu: LocalDate, izinSec: IzinSec, gunAc: (LocalDate) -> Unit) {
    val bugun = k.bugun ?: return
    val gercek = maxOf(bugun, telefonGunu)
    val z = remember(k) { Zincir(k) }
    val buAy = ayBasi(gercek)
    // Bir yıl ileriye gezilir ki tatiller görünsün, izinler işaretlensin
    val ilkAy = ayBasi(listOfNotNull(k.gunler.keys.firstOrNull(), bugun).min())
    val sonAy = maxOf(LocalDate.of(gercek.year, 12, 1), buAy.plusMonths(12))
    fun sira(ay: LocalDate) = ChronoUnit.MONTHS.between(ilkAy, ay).toInt()
    val aySayisi = sira(sonAy) + 1      // sayı olarak alınır: her çizimde yenilenen bir tarih, ekranı durmadan yeniden çizdirir
    val sayfalar = rememberPagerState(sira(buAy)) { aySayisi }
    var secili by rememberSaveable { mutableStateOf(gercek) }
    var yilAcik by rememberSaveable { mutableStateOf(false) }
    var yil by rememberSaveable { mutableIntStateOf(gercek.year) }
    val is_ = rememberCoroutineScope()
    val ay = ilkAy.plusMonths(sayfalar.targetPage.toLong())

    BackHandler(yilAcik) { yilAcik = false }
    Column(Modifier.fillMaxSize()) {
        Row(Modifier.fillMaxWidth().padding(start = Kenar - 8.dp, end = Kenar - 10.dp, top = 8.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
            Row(
                Modifier.clip(RoundedCornerShape(10.dp)).clickable(role = Role.Button, onClickLabel = if (yilAcik) "Aya dön" else "Yılı göster") { yil = ay.year; yilAcik = !yilAcik }
                    .heightIn(min = 44.dp).padding(horizontal = 8.dp),
                Arrangement.spacedBy(6.dp), Alignment.CenterVertically,
            ) {
                Yazi(if (yilAcik) "$yil" else Tarih.ayYil(ay), 20, kalin = true, satir = 1)
                val c = Renk.soluk
                Canvas(Modifier.size(16.dp)) { acilirOk(c, yilAcik) }
            }
            Row {
                if (yilAcik) Oklar(yil > ilkAy.year, yil < sonAy.year) { yil += it }
                else Oklar(sayfalar.targetPage > 0, sayfalar.targetPage < aySayisi - 1) { is_.launch { sayfalar.animateScrollToPage(sayfalar.targetPage + it) } }
            }
        }
        if (yilAcik) {
            Yil(k, z, yil, bugun, gercek, { it in ilkAy..sonAy }) { yilAcik = false; is_.launch { sayfalar.scrollToPage(sira(it)) } }
            return@Column
        }
        BoxWithConstraints(Modifier.fillMaxSize()) {
            // Alttaki özete yer kaldıkça satırlar açılır
            val satir = ((maxHeight - 230.dp) / 6).coerceIn(46.dp, 58.dp)
            Column(Modifier.fillMaxWidth().verticalScroll(rememberScrollState())) {
                Row(Modifier.fillMaxWidth().padding(horizontal = Kenar - 4.dp).padding(top = 8.dp, bottom = 6.dp)) {
                    Tarih.GUN_KISA.forEachIndexed { i, g -> Yazi(g, 13, Modifier.weight(1f), renk = if (i > 4) Renk.silik else Renk.soluk, hiza = TextAlign.Center, sabit = true) }
                }
                HorizontalPager(sayfalar, beyondViewportPageCount = 1, verticalAlignment = Alignment.Top) { s -> Ay(k, z, ilkAy.plusMonths(s.toLong()), bugun, gercek, secili, satir) { secili = it } }
                Column(Modifier.fillMaxWidth().padding(horizontal = Kenar)) {
                    Box(Modifier.fillMaxWidth().padding(top = 6.dp, bottom = 12.dp).height(1.dp).background(Renk.kenar))
                    Ayrinti(k, z, ay, bugun, gercek, if (secili.year == ay.year && secili.month == ay.month) secili else null, hat, izinSec, gunAc)
                }
            }
        }
    }
}

// ---------------------------------------------------------------- ay
@Composable
private fun Ay(k: Kayitlar, z: Zincir, ay: LocalDate, bugun: LocalDate, gercek: LocalDate, secili: LocalDate, satir: Dp, sec: (LocalDate) -> Unit) {
    val bos = ay.dayOfWeek.value - 1
    val n = ay.lengthOfMonth()
    val bag = Renk.dolgu
    // Ay değişince alttaki yazı zıplamasın diye her ay altı satırlık yer tutar
    Column(Modifier.fillMaxWidth().height(satir * 6).padding(horizontal = Kenar - 4.dp)) {
        for (hafta in 0 until (bos + n + 6) / 7) Row(
            Modifier.fillMaxWidth().height(satir).drawBehind {
                // Kapanan günleri birbirine bağlayan parçalar
                val w = size.width / 7
                for (i in 0..5) {
                    val g = hafta * 7 + i - bos
                    if (g < 0 || g + 1 >= n) continue
                    val t = ay.plusDays(g.toLong())
                    if (z.halka(t) && z.halka(t.plusDays(1))) drawRect(bag, Offset(w * (i + 0.5f), size.height / 2 - 5.dp.toPx()), Size(w, 10.dp.toPx()))
                }
            },
        ) {
            for (i in 0..6) {
                val g = hafta * 7 + i - bos
                if (g in 0 until n) Kutu(k, z, ay.plusDays(g.toLong()), bugun, gercek, secili, Modifier.weight(1f).height(satir), sec) else Spacer(Modifier.weight(1f))
            }
        }
    }
}

@Composable
private fun Kutu(k: Kayitlar, z: Zincir, t: LocalDate, bugun: LocalDate, gercek: LocalDate, secili: LocalDate, modifier: Modifier, sec: (LocalDate) -> Unit) {
    val r = Renk
    val g = k.gunler[t]
    val sn = g?.saniye ?: 0
    val halka = z.halka(t)
    val kacan = z.kacan(t, bugun)
    val kirildi = kacan && z.kirildi(t, bugun)
    val izinli = sn == 0 && g?.izinli == true
    val alt = if (sn > 0) Sure.kisa(sn) else if (izinli) "izin" else if (z.resmiTatil(t)) "tatil" else ""
    val yazi = when {
        halka -> Color.White
        sn > 0 -> r.murekkep
        izinli -> r.soluk
        !z.zorunlu(t) -> r.silik
        t > bugun -> r.soluk
        else -> r.murekkep
    }
    Box(
        modifier.padding(horizontal = 3.dp, vertical = 2.5.dp)
            .drawBehind {
                val kose = CornerRadius(11.dp.toPx())
                if (halka) drawRoundRect(r.dolgu, cornerRadius = kose) else if (sn > 0) drawRoundRect(r.acik, cornerRadius = kose) else if (izinli) drawRoundRect(r.oluk, cornerRadius = kose)
                if (kacan) {
                    val i = 0.8.dp.toPx()
                    drawRoundRect(if (kirildi) r.uyariCizgi else if (sn > 0) r.orta else r.silik, Offset(i, i), Size(size.width - 2 * i, size.height - 2 * i), kose, Stroke(1.5.dp.toPx(), pathEffect = PathEffect.dashPathEffect(floatArrayOf(4.dp.toPx(), 3.dp.toPx()))))
                }
                if (t == secili) {
                    val d = 2.2.dp.toPx()
                    drawRoundRect(r.murekkep, Offset(-d, -d), Size(size.width + 2 * d, size.height + 2 * d), CornerRadius(kose.x + d), Stroke(2.dp.toPx()))
                }
                if (t == gercek && !halka) drawCircle(r.vurgu, 2.5.dp.toPx(), Offset(size.width - 7.dp.toPx(), 7.dp.toPx()))
            }
            .clip(RoundedCornerShape(11.dp)).clickable(role = Role.Button) { sec(t) }
            .semantics { contentDescription = Tarih.uzun(t) + (if (sn > 0) ", ${Sure.uzun(sn)}" else "") + (if (halka) ", halka kapandı" else if (izinli) ", izinli" else "") },
        Alignment.Center,
    ) {
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            Yazi("${t.dayOfMonth}", if (alt.isEmpty()) 14 else 12, renk = yazi, kalin = t == gercek, sabit = true)
            if (alt.isNotEmpty()) Yazi(alt, if (sn > 0) 14 else 11, renk = if (halka) Color.White else if (sn > 0) r.ortaYazi else if (izinli) r.soluk else r.silik, kalin = sn > 0, sabit = true, satir = 1)
        }
    }
}

/** Seçilen günün özeti; başka aya geçilince o ayın toplamı. */
@Composable
private fun Ayrinti(k: Kayitlar, z: Zincir, ay: LocalDate, bugun: LocalDate, gercek: LocalDate, gun: LocalDate?, hat: Hat?, izinSec: IzinSec, gunAc: (LocalDate) -> Unit) {
    val rapor = remember(k, ay) { Rapor(k, z, ay, true, bugun) }
    if (gun != null) {
        val g = k.gunler[gun]
        val sn = g?.saniye ?: 0
        val kirildi = z.kirildi(gun, bugun)
        Baslik(
            Tarih.uzun(gun),
            when {
                sn > 0 -> Sure.uzun(sn)
                g?.izinli == true -> "izinli"
                z.resmiTatil(gun) -> "resmî tatil"
                z.kacan(gun, bugun) -> if (kirildi) "zincir kırıldı" else "çizilmedi"
                else -> ""
            },
            if (z.halka(gun)) Renk.vurgu else if (sn > 0) Renk.murekkep else if (kirildi) Renk.uyari else Renk.soluk,
        )
        if (sn > 0 && !z.halka(gun) && gun < bugun && g?.izinli != true) Yazi("Hedef ${Sure.uzun(k.hedef(gun))} idi.", 14, renk = Renk.soluk)
        k.goz[gun]?.let {
            Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(10.dp)).clickable(role = Role.Button, onClickLabel = "Günün dökümü") { gunAc(gun) }.padding(top = 10.dp)) {
                Mezura(it, aralik(k, gun, it), Gorunum.YalnizKalip, boy = 14.dp)
                GitSatiri("Günün dökümü")
            }
        }
        IzinSatiri(k, z, gun, gercek, hat, izinSec)
        Bosluk(10.dp)
    }
    if (gun == null || rapor.toplam > 0) Baslik(if (gun == null) Tarih.ayYil(ay) else "Bu ay".takeIf { ay == ayBasi(gercek) } ?: Tarih.ay(ay), if (rapor.toplam > 0) Sure.uzun(rapor.toplam) else "kayıt yok", if (rapor.toplam > 0) Renk.murekkep else Renk.silik, gun == null)
    if (rapor.isGunu > 0) Yazi("${rapor.isGunu} iş gününde ${rapor.halkaSayisi} halka", 14, renk = Renk.soluk)
    Bosluk(16.dp)
}

/** Günü izinli işaretlemek; işaretliyse kaç iş günü sürdüğü, dönüş günü ve kaldırmak. */
@Composable
private fun IzinSatiri(k: Kayitlar, z: Zincir, gun: LocalDate, bugun: LocalDate, hat: Hat?, izinSec: IzinSec) {
    val izin = remember(k) { Izinler(k, z) }
    val haber = izinHaberi(k, gun, hat)
    if (!k.izinli(gun)) {
        if (haber.isNotEmpty()) Yazi(haber, 14, Modifier.padding(top = 4.dp), renk = Renk.soluk)
        if (izin.olur(gun, bugun)) Bag("İzinli işaretle", Modifier.offset(x = (-8).dp)) { izinSec(gun, Izin.IZINLI) }
        return
    }
    if (izin.kayitVar(gun)) KayitSil(gun, izinSec)
    else izin.donus(gun).let { if (it > bugun) Yazi("İşe dönüş ${Tarih.uzun(it)}", 14, Modifier.padding(top = 2.dp), renk = Renk.soluk) }
    if (haber.isNotEmpty()) Yazi(haber, 14, Modifier.padding(top = 2.dp), renk = Renk.soluk)
    val az = izin.uc(gun, false)
    val cok = izin.uc(gun, true)
    Row(Modifier.fillMaxWidth(), verticalAlignment = Alignment.CenterVertically) {
        SimgeDugme("Bir gün az", { izinSec(az!!, Izin.YOK) }, Modifier.offset(x = (-14).dp), acik = az != null) { ok(it, false) }
        Yazi("${izin.say(gun)} gün" + (if (k.saniye(gun) > 0) " izin" else ""), 16, Modifier.offset(x = (-14).dp).widthIn(min = 56.dp), kalin = true, hiza = TextAlign.Center, satir = 1)
        SimgeDugme("Bir gün daha", { izinSec(cok!!, Izin.IZINLI) }, Modifier.offset(x = (-14).dp), acik = cok != null) { ok(it, true) }
        Bag("Kaldır", renk = Renk.soluk) { izinSec(gun, Izin.YOK) }
    }
}

/** İzinli günde uzunca bir kayıt var: erken çıktığı gün olabilir, bilgisayarı başkası da kullanmış olabilir. */
@Composable
fun KayitSil(gun: LocalDate, izinSec: IzinSec) {
    var sor by remember(gun) { mutableStateOf(false) }
    if (!sor) Bag("Bu kayıt benim değil", Modifier.offset(x = (-8).dp), renk = Renk.soluk) { sor = true }
    else Row(verticalAlignment = Alignment.CenterVertically) {
        Yazi("Silinsin mi?", 15, Modifier.padding(end = 8.dp), kalin = true)
        Bag("Evet", renk = Renk.uyari) { izinSec(gun, Izin.KAYIT_SILINDI) }
        Bag("Hayır", renk = Renk.soluk) { sor = false }
    }
}

@Composable
private fun Baslik(sol: String, sag: String, renk: Color, kalin: Boolean = true) = Row(Modifier.fillMaxWidth(), Arrangement.SpaceBetween, Alignment.CenterVertically) {
    Yazi(sol, if (kalin) 17 else 15, kalin = kalin, satir = 1)
    Yazi(sag, if (kalin) 17 else 15, renk = renk, kalin = true, satir = 1)
}

@Composable
fun GitSatiri(metin: String) = Row(Modifier.fillMaxWidth().heightIn(min = 38.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
    Yazi(metin, 15, renk = Renk.soluk)
    val c = Renk.soluk
    Canvas(Modifier.size(16.dp)) { ok(c, true, 1.8.dp) }
}

// ---------------------------------------------------------------- yıl
@Composable
private fun Yil(k: Kayitlar, z: Zincir, yil: Int, bugun: LocalDate, gercek: LocalDate, acilir: (LocalDate) -> Boolean, ac: (LocalDate) -> Unit) {
    val r = Renk
    var toplam = 0
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(horizontal = Kenar - 6.dp)) {
        for (satir in 0..3) Row(Modifier.fillMaxWidth().padding(top = 8.dp)) {
            for (sutun in 0..2) {
                val ay = LocalDate.of(yil, satir * 3 + sutun + 1, 1)
                val sn = (0L until ay.lengthOfMonth()).sumOf { k.saniye(ay.plusDays(it)) }
                toplam += sn
                BoxWithConstraints(Modifier.weight(1f).clip(RoundedCornerShape(12.dp)).clickable(enabled = acilir(ay), role = Role.Button) { ac(ay) }.padding(6.dp)) {
                    val adim: Dp = maxWidth / 7
                    Column {
                        Row(Modifier.fillMaxWidth().padding(end = 2.dp, bottom = 4.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
                            Yazi(Tarih.ay(ay).take(3), 14, renk = if (ay == ayBasi(gercek)) r.vurgu else r.murekkep, kalin = true, sabit = true)
                            if (sn > 0) Yazi(Sure.toplam(sn), 12, renk = r.soluk, sabit = true)
                        }
                        Canvas(Modifier.fillMaxWidth().height(adim * 6)) {
                            val a = adim.toPx()
                            val b = a - 2.2.dp.toPx()
                            val bos = ay.dayOfWeek.value - 1
                            for (i in 0 until ay.lengthOfMonth()) {
                                val t = ay.plusDays(i.toLong())
                                val s = k.saniye(t)
                                val izinli = s == 0 && k.izinli(t)
                                val soluk = s == 0 && (izinli || t.dayOfWeek == DayOfWeek.SUNDAY || t.dayOfWeek == DayOfWeek.SATURDAY || t > bugun)
                                val c = if (soluk) lerp(r.oluk, r.zemin, 0.45f) else if (z.halka(t)) r.dolgu else if (s > 0) r.orta else if (z.kirildi(t, bugun)) r.uyariCizgi else r.oluk
                                val yer = Offset((bos + i) % 7 * a, (bos + i) / 7 * a)
                                drawRoundRect(c, yer, Size(b, b), CornerRadius(3.dp.toPx()))
                                if (izinli) 0.7.dp.toPx().let { i -> drawRoundRect(r.silik, yer + Offset(i, i), Size(b - 2 * i, b - 2 * i), CornerRadius(2.5.dp.toPx()), Stroke(1.4.dp.toPx())) }
                                if (t == gercek) drawRoundRect(r.murekkep, yer - Offset(1.2.dp.toPx(), 1.2.dp.toPx()), Size(b + 2.4.dp.toPx(), b + 2.4.dp.toPx()), CornerRadius(4.dp.toPx()), Stroke(1.5.dp.toPx()))
                            }
                        }
                    }
                }
            }
        }
        Row(Modifier.fillMaxWidth().padding(horizontal = 6.dp, vertical = 12.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
            Yazi("Toplam ${Sure.toplam(toplam)}", 15, kalin = true)
            Yazi("En uzun zincir ${z.enUzun(bugun)} gün", 15, renk = r.soluk)
        }
    }
}
