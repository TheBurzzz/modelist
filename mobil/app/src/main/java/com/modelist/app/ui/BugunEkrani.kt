package com.modelist.app.ui

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.border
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
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.offset
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.coerceIn
import androidx.compose.ui.unit.dp
import com.modelist.app.Yeni
import com.modelist.cekirdek.BugunHali
import com.modelist.cekirdek.Durum
import com.modelist.cekirdek.Gidis
import com.modelist.cekirdek.Hat
import com.modelist.cekirdek.Izin
import com.modelist.cekirdek.Izinler
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Rapor
import com.modelist.cekirdek.Sure
import com.modelist.cekirdek.Tarih
import com.modelist.cekirdek.Zincir
import com.modelist.cekirdek.haftaBasi
import com.modelist.cekirdek.izinDurumu
import java.time.LocalDate
import java.time.LocalDateTime
import java.time.ZoneId

/** Bugünün halkası, ışığı, mezurası ve zincir. Bilgisayardaki gibi: başka ne yapıldığı burada görünmez. */
@Composable
fun BugunEkrani(k: Kayitlar, hat: Hat?, simdi: LocalDateTime, yeni: Yeni?, ayarAc: () -> Unit, tara: Tara, guncelle: () -> Unit, izinSec: IzinSec, gunAc: (LocalDate) -> Unit, haftaAc: () -> Unit) {
    val bugun = k.bugun ?: return
    val telefonGunu = simdi.toLocalDate()
    val canli = hat == Hat.Canli && bugun == simdi.toLocalDate()
    // Işık yanıkken süreyi telefon yürütür; bilgisayar her değişiklikte ve birkaç dakikada bir doğrusunu yollar
    val gecen = if (canli && k.kalipta) (simdi.atZone(ZoneId.systemDefault()).toEpochSecond() - k.zaman).coerceIn(0, 300).toInt() else 0
    val h = BugunHali(k, bugun, k.sn + gecen, simdi)
    // İzinli gün telefonun gününe göredir: bilgisayar kapalıyken elde dünün kayıtları olabilir
    val izinli = k.izinli(telefonGunu)
    val durum = if (izinli) izinDurumu(k, telefonGunu, hat) else if (canli) h.canli(k.kalipta) else h.eski(hat)

    BoxWithConstraints(Modifier.fillMaxSize()) {
        val cap = (minOf(maxWidth * 0.66f, maxHeight * 0.36f)).coerceIn(180.dp, 280.dp)
        Column(Modifier.fillMaxWidth().verticalScroll(rememberScrollState()).heightIn(min = maxHeight).padding(horizontal = Kenar)) {
            Row(Modifier.fillMaxWidth().padding(top = 8.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
                Yazi(Tarih.uzun(if (izinli) telefonGunu else bugun), 20, kalin = true, satir = 1)
                SimgeDugme("Ayarlar", ayarAc, Modifier.offset(x = 10.dp)) { ayarSimgesi(it) }
            }
            if (yeni != null) YeniSurum(yeni, guncelle)

            Spacer(Modifier.weight(1f).heightIn(min = 12.dp))
            Box(Modifier.align(Alignment.CenterHorizontally), Alignment.Center) { if (izinli) IzinliHalka(if (bugun == telefonGunu) h else null, cap) else Halka(h, cap) }
            Spacer(Modifier.weight(0.7f).heightIn(min = 14.dp))

            DurumYazisi(durum, if (canli) k.kalipta else null, isikli = !izinli)
            if (hat == null) KarekodTara(tara, Modifier.align(Alignment.CenterHorizontally))
            else if (izinli) Bag("Geri al", Modifier.align(Alignment.CenterHorizontally)) { izinSec(telefonGunu, Izin.YOK) }
            // Çizim başladıysa işte demektir; erken çıkılan gün takvimden işaretlenir
            else if (h.z.isGunu(telefonGunu) && (bugun < telefonGunu || (bugun == telefonGunu && h.sn == 0)))
                Bag("Bugün işte değilim", Modifier.align(Alignment.CenterHorizontally), renk = Renk.soluk) { izinSec(telefonGunu, Izin.IZINLI) }
            Spacer(Modifier.weight(1f).heightIn(min = 16.dp))

            if (!izinli || (bugun == telefonGunu && k.goz[bugun] != null)) Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(10.dp)).clickable(role = Role.Button, onClickLabel = "Günün dökümü") { gunAc(bugun) }) {
                val g = k.goz[bugun]
                Mezura(g, aralik(k, bugun, g), Gorunum.YalnizKalip, simdi = if (canli) simdi.hour * 60 + simdi.minute else null)
                GitSatiri("Günün dökümü")
            }
            if (izinli && remember(k) { Izinler(k, h.z) }.kayitVar(telefonGunu)) KayitSil(telefonGunu, izinSec)
            Bosluk(8.dp)
            ZincirKarti(k, h, if (izinli) telefonGunu else bugun)
            val rapor = remember(k) { Rapor(k, Zincir(k), haftaBasi(bugun), false, bugun) }
            if (rapor.gidis != Gidis.KayitYok) GidisSatiri(rapor, haftaAc) else Bosluk(12.dp)
        }
    }
}

@Composable
private fun Halka(h: BugunHali, cap: Dp, alt: String? = null) {
    val r = Renk
    val oran = (h.sn.toFloat() / h.hedef).coerceIn(0f, 1f)
    Box(Modifier.size(cap), Alignment.Center) {
        Canvas(Modifier.fillMaxSize()) {
            val kalin = size.width * 0.082f
            val ic = kalin / 2 + 2.dp.toPx()
            val yer = Offset(ic, ic)
            val boy = Size(size.width - 2 * ic, size.height - 2 * ic)
            drawArc(r.oluk, 0f, 360f, false, yer, boy, style = Stroke(kalin))
            if (oran > 0f) drawArc(Brush.linearGradient(listOf(r.halkaBas, r.vurgu), Offset(size.width * 0.3f, 0f), Offset(size.width * 0.7f, size.height)), -90f, maxOf(0.5f, 360 * oran), false, yer, boy, style = Stroke(kalin, cap = StrokeCap.Round))
            if (h.kapandi) {
                val m = Offset(center.x, ic)
                drawCircle(r.zemin, kalin * 1.08f, m)
                drawCircle(r.dolgu, kalin * 0.86f, m)
                tik(Color.White, m, kalin * 0.78f, kalin * 0.16f)
            }
        }
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            Yazi(Sure.kronometre(h.sn), (cap.value * 0.178f).toInt(), renk = if (h.sn == 0) r.silik else r.murekkep, kalin = true, sabit = true, satir = 1)
            Yazi(alt ?: h.halkaAlti, maxOf(13f, cap.value * 0.062f).toInt(), renk = if (h.kapandi) r.vurgu else r.soluk, kalin = h.kapandi, sabit = true, satir = 1)
            if (h.fazla.isNotEmpty()) Yazi(h.fazla, maxOf(12f, cap.value * 0.055f).toInt(), renk = r.soluk, sabit = true, satir = 1)
        }
    }
}

/** İzinli günün halkası boştur; [h]: o gün erken çıkıldıysa çizilmiş olan. */
@Composable
private fun IzinliHalka(h: BugunHali?, cap: Dp) {
    if (h != null && h.sn > 0) return Halka(h, cap, if (h.kapandi) null else "izinli, sayılmıyor")
    val r = Renk
    Box(Modifier.size(cap), Alignment.Center) {
        Canvas(Modifier.fillMaxSize()) { drawCircle(r.oluk, size.width / 2 - 2.dp.toPx() - size.width * 0.041f, style = Stroke(size.width * 0.082f)) }
        Column(horizontalAlignment = Alignment.CenterHorizontally) {
            Yazi("İzinli", (cap.value * 0.15f).toInt(), renk = r.soluk, kalin = true, sabit = true, satir = 1)
            Yazi("bugün sayılmıyor", maxOf(13f, cap.value * 0.062f).toInt(), renk = r.soluk, sabit = true, satir = 1)
        }
    }
}

@Composable
private fun DurumYazisi(d: Durum, isik: Boolean?, isikli: Boolean = true) {
    val renk = when (d.onem) { Durum.Onem.Kalip -> Renk.vurgu; Durum.Onem.Duz -> Renk.murekkep; Durum.Onem.Sonuk -> Renk.soluk; Durum.Onem.Uyari -> Renk.uyari }
    Column(Modifier.fillMaxWidth(), horizontalAlignment = Alignment.CenterHorizontally) {
        Row(verticalAlignment = Alignment.CenterVertically) {
            if (isikli) { Isik(isik); Spacer(Modifier.width(6.dp)) }
            Yazi(d.baslik, 20, renk = renk, kalin = true, hiza = TextAlign.Center)
        }
        Yazi(d.metin, 15, Modifier.heightIn(min = 22.dp).padding(horizontal = 12.dp), renk = Renk.soluk, hiza = TextAlign.Center)
    }
}

@Composable
private fun KarekodTara(tara: Tara, modifier: Modifier) {
    var hata by remember { mutableStateOf<String?>(null) }
    Column(modifier, horizontalAlignment = Alignment.CenterHorizontally) {
        Bag("Karekodu tara") { tara { hata = it } }
        hata?.let { Yazi(it, 14, renk = Renk.uyari, hiza = TextAlign.Center) }
    }
}

@Composable
private fun ZincirKarti(k: Kayitlar, h: BugunHali, isaretli: LocalDate) {
    val z = h.z.say(h.bugun)
    val al = h.z.aliskanlik
    val en = h.z.enUzun(h.bugun)
    Row(
        Modifier.fillMaxWidth().clip(RoundedCornerShape(16.dp)).background(Renk.kart).border(1.dp, Renk.kenar, RoundedCornerShape(16.dp)).padding(start = 16.dp, end = 12.dp, top = 14.dp, bottom = 10.dp),
        verticalAlignment = Alignment.CenterVertically,
    ) {
        Yazi("$z", 34, renk = if (z == 0) Renk.silik else if (h.z.tehlikede(h.bugun)) Renk.uyari else Renk.vurgu, kalin = true, sabit = true, satir = 1)
        Column(Modifier.padding(start = 10.dp).weight(1f)) {
            Yazi("günlük zincir", 14, kalin = true, sabit = true, satir = 1)
            Yazi(
                if (al == 0) "her gün bir halka" else if (al < Zincir.ALISKANLIK) "alışkanlık $al/${Zincir.ALISKANLIK}" else if (en > z) "en uzun $en" else "en uzun zincirin",
                13, renk = Renk.soluk, sabit = true, satir = 1,
            )
        }
        Halkalar(k, h.z, h.bugun, h.sn, Renk.kart, isaretli = isaretli)
    }
}

/** Bu haftanın gidişi; basınca haftalık rapor açılır. */
@Composable
private fun GidisSatiri(r: Rapor, ac: () -> Unit) = Row(
    Modifier.fillMaxWidth().padding(vertical = 4.dp).clip(RoundedCornerShape(10.dp)).clickable(role = Role.Button, onClick = ac).heightIn(min = 48.dp),
    verticalAlignment = Alignment.CenterVertically,
) {
    GidisOku(r.renk(), r.yon)
    Yazi(r.baslik, 15, Modifier.padding(start = 10.dp).weight(1f), renk = if (r.yon == 0) Renk.murekkep else r.renk(), kalin = true, satir = 1)
    if (r.gunSayisi > 0) Yazi("günde ${Sure.uzun(r.ortalama)}", 15, Modifier.padding(horizontal = 8.dp), renk = Renk.soluk, satir = 1)
    val c = Renk.soluk
    Canvas(Modifier.size(16.dp)) { ok(c, true, 1.8.dp) }
}

@Composable
fun YeniSurum(y: Yeni, guncelle: () -> Unit) = Row(
    Modifier.fillMaxWidth().padding(top = 6.dp).clip(RoundedCornerShape(12.dp)).background(Renk.acik).padding(start = 14.dp, end = 6.dp),
    Arrangement.SpaceBetween, Alignment.CenterVertically,
) {
    Yazi(y.hata ?: "Modelist ${y.surum.ad} ${if (y.yuzde == null) "hazır" else "indiriliyor"}", 15, Modifier.weight(1f).padding(vertical = 10.dp), renk = if (y.hata != null) Renk.uyari else Renk.murekkep)
    if (y.yuzde != null) Yazi("%${y.yuzde}", 15, Modifier.padding(12.dp), renk = Renk.vurgu, kalin = true) else Bag("Güncelle", bas = guncelle)
}
