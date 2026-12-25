package com.modelist.app.ui

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.awaitEachGesture
import androidx.compose.foundation.gestures.awaitFirstDown
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.ripple
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberUpdatedState
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.PathEffect
import androidx.compose.ui.graphics.StrokeCap
import androidx.compose.ui.graphics.StrokeJoin
import androidx.compose.ui.graphics.drawscope.DrawScope
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.clipRect
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.TextMeasurer
import androidx.compose.ui.text.drawText
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Rapor
import com.modelist.cekirdek.Zincir
import java.time.LocalDate
import kotlin.math.abs

val Kenar = 20.dp

// ---------------------------------------------------------------- düğmeler
/** Dokunulan yazı. */
@Composable
fun Bag(metin: String, modifier: Modifier = Modifier, renk: Color = Renk.vurgu, boy: Int = 15, bas: () -> Unit) {
    Box(modifier.clip(RoundedCornerShape(10.dp)).clickable(role = Role.Button, onClick = bas).heightIn(min = 44.dp).padding(horizontal = 8.dp), Alignment.Center) { Yazi(metin, boy, renk = renk, kalin = true) }
}

@Composable
fun Dugme(metin: String, modifier: Modifier = Modifier, bas: () -> Unit) {
    Box(modifier.fillMaxWidth().clip(RoundedCornerShape(16.dp)).background(Renk.dolgu).clickable(role = Role.Button, onClick = bas).heightIn(min = 56.dp).padding(horizontal = 20.dp), Alignment.Center) { Yazi(metin, 17, renk = Color.White, kalin = true) }
}

/** Yuvarlak, kenarsız simge düğmesi. */
@Composable
fun SimgeDugme(ad: String, bas: () -> Unit, modifier: Modifier = Modifier, acik: Boolean = true, ciz: DrawScope.(Color) -> Unit) {
    val renk = if (acik) Renk.murekkep else Renk.silik.copy(alpha = 0.5f)
    Box(
        modifier.size(44.dp).semantics { contentDescription = ad }
            .clickable(remember { MutableInteractionSource() }, ripple(bounded = false, radius = 24.dp), enabled = acik, role = Role.Button, onClick = bas),
        Alignment.Center,
    ) { Canvas(Modifier.size(22.dp)) { ciz(renk) } }
}

/** Yanındaki iki ok: önceki, sonraki. */
@Composable
fun Oklar(geri: Boolean, ileri: Boolean, git: (Int) -> Unit) {
    SimgeDugme("Önceki", { git(-1) }, acik = geri) { ok(it, false) }
    SimgeDugme("Sonraki", { git(1) }, acik = ileri) { ok(it, true) }
}

/** Parmak gezdikçe altındaki yatay yeri (0..1) verir. Yana gezdirirken sayfa dönmez, aşağı çekince sayfa kayar. */
@Composable
fun Modifier.gezdir(haber: ((Float) -> Unit)?): Modifier {
    val son by rememberUpdatedState(haber)
    if (haber == null) return this
    return pointerInput(Unit) {
        awaitEachGesture {
            fun soyle(x: Float) { son?.invoke((x / size.width).coerceIn(0f, 0.9999f)) }
            val bas = awaitFirstDown()
            soyle(bas.position.x)
            var bizim = false
            while (true) {
                val c = awaitPointerEvent().changes.firstOrNull { it.id == bas.id } ?: break
                if (!c.pressed || (c.isConsumed && !bizim)) break
                if (!bizim && abs(c.position.x - bas.position.x) > viewConfiguration.touchSlop) bizim = true
                if (bizim) { soyle(c.position.x); c.consume() }
            }
        }
    }
}

// ---------------------------------------------------------------- küçük çizimler
fun DrawScope.ok(renk: Color, saga: Boolean, kalin: Dp = 2.2.dp) {
    val w = size.width * 0.17f
    val h = size.height * 0.31f
    val y = if (saga) 1f else -1f
    val p = Path().apply { moveTo(center.x - w * y, center.y - h); lineTo(center.x + w * y, center.y); lineTo(center.x - w * y, center.y + h) }
    drawPath(p, renk, style = Stroke(kalin.toPx(), cap = StrokeCap.Round, join = StrokeJoin.Round))
}

fun DrawScope.acilirOk(renk: Color, yukari: Boolean) {
    val w = size.width * 0.30f
    val h = size.height * 0.16f * if (yukari) -1 else 1
    val p = Path().apply { moveTo(center.x - w, center.y - h); lineTo(center.x, center.y + h); lineTo(center.x + w, center.y - h) }
    drawPath(p, renk, style = Stroke(2.dp.toPx(), cap = StrokeCap.Round, join = StrokeJoin.Round))
}

fun DrawScope.tik(renk: Color, m: Offset, boy: Float, kalin: Float) {
    val p = Path().apply { moveTo(m.x - boy * 0.42f, m.y + boy * 0.02f); lineTo(m.x - boy * 0.10f, m.y + boy * 0.32f); lineTo(m.x + boy * 0.44f, m.y - boy * 0.30f) }
    drawPath(p, renk, style = Stroke(kalin, cap = StrokeCap.Round, join = StrokeJoin.Round))
}

/** Ayarlar: bilgisayardakiyle aynı kaydırmalı simge. */
fun DrawScope.ayarSimgesi(renk: Color) {
    val k = 1.8.dp.toPx()
    val top = 2.8.dp.toPx()
    for ((i, x) in listOf(0.36f, 0.68f, 0.30f).withIndex()) {
        val y = size.height * (0.2f + 0.3f * i)
        drawLine(renk, Offset(size.width * 0.04f, y), Offset(size.width * 0.96f, y), k, StrokeCap.Round)
        drawCircle(renk, top, Offset(size.width * x, y))
    }
}

/** Gidişin oku: 1 yukarı, 0 sağa, -1 aşağı. */
fun DrawScope.gidisOku(renk: Color, yon: Int) {
    val b = size.minDimension * 0.38f
    val u = size.minDimension * 0.27f
    val k = Stroke(size.minDimension * 0.13f, cap = StrokeCap.Round, join = StrokeJoin.Round)
    val d = when (yon) { 1 -> Offset(0f, -1f); -1 -> Offset(0f, 1f); else -> Offset(1f, 0f) }
    val yan = Offset(-d.y, d.x)
    val uc = center + d * b
    drawLine(renk, center - d * b, uc, k.width, StrokeCap.Round)
    drawPath(Path().apply { (uc - d * u + yan * u).let { moveTo(it.x, it.y) }; lineTo(uc.x, uc.y); (uc - d * u - yan * u).let { lineTo(it.x, it.y) } }, renk, style = k)
}

@Composable fun GidisOku(renk: Color, yon: Int, boy: Dp = 18.dp) = Canvas(Modifier.size(boy)) { gidisOku(renk, yon) }

/** Gözün küçüğü. */
fun DrawScope.goz(renk: Color) {
    val w = size.width / 2
    val h = size.width * 0.31f
    val p = Path().apply {
        moveTo(center.x - w, center.y)
        cubicTo(center.x - w * 0.48f, center.y - h * 1.33f, center.x + w * 0.48f, center.y - h * 1.33f, center.x + w, center.y)
        cubicTo(center.x + w * 0.48f, center.y + h * 1.33f, center.x - w * 0.48f, center.y + h * 1.33f, center.x - w, center.y)
        close()
    }
    drawPath(p, renk, style = Stroke(1.6.dp.toPx(), join = StrokeJoin.Round))
    drawCircle(renk, size.width * 0.15f, center)
}

@Composable
fun Nokta(renk: Color, boy: Dp = 8.dp) = Box(Modifier.size(boy).background(renk, CircleShape))

/** Saatin yanındaki ışık: yeşil sayılıyor, kırmızı sayılmıyor, halka: bilinmiyor. */
@Composable
fun Isik(yaniyor: Boolean?) {
    val renk = when (yaniyor) { true -> Renk.yesilIsik; false -> Renk.kirmiziIsik; null -> Renk.silik }
    Canvas(Modifier.size(22.dp)) {
        if (yaniyor == null) drawCircle(renk, 5.dp.toPx(), style = Stroke(1.8.dp.toPx()))
        else {
            drawCircle(renk.copy(alpha = 0.20f), 10.dp.toPx())
            drawCircle(renk, 6.dp.toPx())
        }
    }
}

@Composable fun Rapor.renk() = if (yon > 0) Renk.iyi else if (yon < 0) Renk.uyari else Renk.soluk
@Composable fun Rapor.zemin() = if (yon > 0) Renk.iyiAcik else if (yon < 0) Renk.uyariAcik else Renk.oluk

/** [arka]: verilirse yazının altındaki çizgi görünmesin diye o renkle örtülür. */
fun DrawScope.yazi(o: TextMeasurer, s: String, boy: Dp, renk: Color, x: Float, y: Float, kalin: Boolean = false, hiza: TextAlign = TextAlign.Center, arka: Color? = null) {
    val r = o.measure(s, yaziBicimi(boy.toSp(), renk, kalin), maxLines = 1, softWrap = false)
    val sol = when (hiza) { TextAlign.Center -> x - r.size.width / 2f; TextAlign.End -> x - r.size.width; else -> x }
    val yer = Offset(sol.coerceIn(0f, maxOf(0f, size.width - r.size.width)), y)
    if (arka != null) drawRect(arka, yer - Offset(3.dp.toPx(), 0f), Size(r.size.width + 6.dp.toPx(), r.size.height.toFloat()))
    drawText(r, topLeft = yer)
}

// ---------------------------------------------------------------- zincir
private val HARF = listOf("P", "S", "Ç", "P", "C", "C", "P")

/**
 * Haftanın iç içe geçen halkaları: kapanan gün dolu, bugün çizildiği kadar dolu, izinli gün ince, kaçan gün kesik çizgi.
 * [bugun]: kayıtların günü. [isaretli]: harfi koyu yazılan gün; kayıtlar eskiyse telefonun günü ondan sonradır.
 */
@Composable
fun Halkalar(k: Kayitlar, z: Zincir, bugun: LocalDate, bugunSn: Int, zemin: Color, modifier: Modifier = Modifier, isaretli: LocalDate = bugun) {
    val gunler = z.haftaGunleri(isaretli)
    val r = Renk
    val o = rememberTextMeasurer()
    val w = if (gunler.size <= 5) 42.dp else if (gunler.size == 6) 37.dp else 32.dp
    val ust = 10.dp
    Canvas(modifier.width(w + (w - ust) * (gunler.size - 1)).height(48.dp)) {
        val en = w.toPx()
        val h = 24.dp.toPx()
        val adim = en - ust.toPx()
        val kalinlik = 5.4.dp.toPx()
        val y = 3.dp.toPx()

        fun halka(i: Int, yalnizCizgi: Boolean) {
            val g = gunler[i]
            val x = i * adim
            val kapali = z.halka(g)
            val sn = if (g == bugun) bugunSn else k.saniye(g)
            val oran = if (kapali) 1f else (sn.toFloat() / k.hedef(g)).coerceIn(0f, 1f)
            fun cerceve(renk: Color, k: Float, ic: Float = 0f, kesik: Boolean = false) = drawRoundRect(
                renk, Offset(x + ic + kalinlik / 2, y + ic), Size(en - kalinlik - 2 * ic, h - 2 * ic), CornerRadius(h / 2 - ic),
                Stroke(k, pathEffect = if (kesik) PathEffect.dashPathEffect(floatArrayOf(4.dp.toPx(), 3.dp.toPx())) else null),
            )
            if (!yalnizCizgi || kapali) cerceve(zemin, kalinlik + 3.4.dp.toPx())
            if (oran == 0f && z.kacan(g, bugun)) { cerceve(r.silik, 1.6.dp.toPx(), 1.dp.toPx(), true); return }
            // İzinli gün boş ama zinciri koparmaz
            if (oran == 0f && k.izinli(g)) { cerceve(r.vurgu, 1.6.dp.toPx(), 1.dp.toPx()); return }
            cerceve(if (kapali) r.dolgu else r.oluk, kalinlik)
            if (!kapali && oran > 0f) clipRect(x - 2, 0f, x + en * oran, size.height) { cerceve(if (g == bugun) r.halkaBas else r.orta, kalinlik) }
        }
        for (i in gunler.indices) halka(i, false)
        // Zincir görünümü: her halka bir sonrakinin altından geçsin diye sağ alt yarısı yeniden çizilir
        for (i in 0 until gunler.size - 1) {
            val x = i * adim
            clipRect(x + en - ust.toPx() - kalinlik, y + h / 2, x + en + 2, y + h + kalinlik) { halka(i, true) }
        }
        for ((i, g) in gunler.withIndex()) {
            val b = g == isaretli
            yazi(o, HARF[g.dayOfWeek.value - 1], 12.dp, if (b) r.murekkep else r.soluk, i * adim + en / 2, y + h + 4.dp.toPx(), b)
        }
    }
}

// ---------------------------------------------------------------- alt çubuk
enum class Sekme(val ad: String) { Bugun("Bugün"), Takvim("Takvim"), Rapor("Rapor") }

/** Bilgisayardaki üst çubuğun aynısı, başparmağın yetiştiği yerde. */
@Composable
fun AltCubuk(sekme: Sekme, sec: (Sekme) -> Unit) {
    val yer = animateFloatAsState(sekme.ordinal.toFloat(), label = "sekme")
    val kart = Renk.kart
    Row(
        Modifier.fillMaxWidth().padding(horizontal = Kenar, vertical = 10.dp).height(54.dp).clip(RoundedCornerShape(16.dp)).background(Renk.oluk).padding(4.dp)
            .drawBehind { val w = size.width / Sekme.entries.size; drawRoundRect(kart, Offset(yer.value * w, 0f), Size(w, size.height), CornerRadius(12.dp.toPx())) },
    ) {
        for (s in Sekme.entries)
            Box(Modifier.weight(1f).height(46.dp).clip(RoundedCornerShape(12.dp)).clickable(role = Role.Tab) { sec(s) }, Alignment.Center) {
                Yazi(s.ad, 16, renk = if (s == sekme) Renk.murekkep else Renk.soluk, kalin = true, satir = 1)
            }
    }
}

@Composable fun Bosluk(boy: Dp) = Spacer(Modifier.height(boy))
