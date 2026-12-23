package com.modelist.app.ui

import androidx.compose.foundation.Canvas
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.RoundRect
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.geometry.toRect
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.Path
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.clipPath
import androidx.compose.ui.text.rememberTextMeasurer
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.modelist.cekirdek.GozGunu
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Tur
import java.time.LocalDate

/** Şerit ne kadarını ele versin: Bugün ve Takvim'de yalnız kalıp ayrılır, raporda iş ile diğer; "Diğer" açılınca hepsi. */
enum class Gorunum { YalnizKalip, Sade, Acik }

fun Renkler.tur(t: Char, g: Gorunum = Gorunum.Sade): Color = when {
    t == Tur.KALIP -> vurgu
    !Tur.disi(t) || g == Gorunum.YalnizKalip -> isRengi
    else -> if (g == Gorunum.Sade) digerRengi else uyariCizgi
}

/** Şeridin aralığı (dakika): işe gelişten iş sonuna, daha geç görüldüyse oraya kadar. */
fun aralik(k: Kayitlar, gun: LocalDate, g: GozGunu?): IntRange {
    val ilk = g?.parcalar?.firstOrNull()?.bas
    val bas = listOfNotNull(k.gunler[gun]?.gelis?.takeIf { it > 0 }, ilk).minOrNull() ?: 510
    val son = maxOf(k.isSonu, g?.parcalar?.lastOrNull()?.son ?: 0)
    return bas..maxOf(son, bas + 60)
}

/**
 * Günün mezurası: üstte saatler ve çeyrek çizgileri, altta o an ne yapıldığı. Bilgisayar başında olunmayan yer boştur.
 * [simdi]: çizgiyle gösterilecek dakika. [oku]: parmak gezdikçe altındaki dakikayla çağrılır, [okunan] orada durur.
 */
@Composable
fun Mezura(g: GozGunu?, aralik: IntRange, gorunum: Gorunum, modifier: Modifier = Modifier, boy: Dp = 60.dp, simdi: Int? = null, okunan: Int? = null, oku: ((Int) -> Unit)? = null) {
    val r = Renk
    val o = rememberTextMeasurer()
    val yazili = boy >= 44.dp
    Canvas(modifier.fillMaxWidth().height(boy).gezdir(oku?.let { { x -> it((aralik.first + x * (aralik.last - aralik.first)).toInt().coerceIn(aralik.first, aralik.last - 1)) } })) {
        val kose = CornerRadius(if (yazili) 8.dp.toPx() else size.height / 2)
        val x = { dk: Number -> size.width * (dk.toFloat() - aralik.first) / (aralik.last - aralik.first) }
        val ust = if (yazili) 27.dp.toPx() else 0f
        clipPath(Path().apply { addRoundRect(RoundRect(size.toRect(), kose)) }) {
            if (yazili) drawRect(r.kart)
            drawRect(r.oluk, Offset(0f, ust), Size(size.width, size.height - ust))
            for (p in g?.parcalar.orEmpty()) {
                if (p.son <= aralik.first || p.bas >= aralik.last) continue
                drawRect(r.tur(g!!.tur(p), gorunum), Offset(x(p.bas), ust), Size(x(p.son) - x(p.bas) + 0.6f, size.height - ust))
            }
            if (yazili) {
                val cizgi = 1.dp.toPx()
                var dk = (aralik.first + 14) / 15 * 15
                while (dk < aralik.last) {
                    val saat = dk % 60 == 0
                    drawLine(if (saat) r.soluk else r.silik, Offset(x(dk), 0f), Offset(x(dk), (if (saat) 25.dp else if (dk % 30 == 0) 9.dp else 5.dp).toPx()), cizgi)
                    if (saat && x(dk) + 19.dp.toPx() < size.width) yazi(o, "${dk / 60}", 12.dp, r.soluk, x(dk) + 4.dp.toPx(), 8.dp.toPx(), true, TextAlign.Start)
                    dk += 15
                }
            }
        }
        if (yazili) drawRoundRect(r.kenar, cornerRadius = kose, style = Stroke(1.dp.toPx()))
        for (dk in listOfNotNull(simdi, okunan)) if (dk in aralik) {
            val sx = x(dk + 0.5f)
            drawLine(r.zemin, Offset(sx, ust), Offset(sx, size.height), 5.dp.toPx())
            drawLine(r.murekkep, Offset(sx, ust - 3.dp.toPx()), Offset(sx, size.height + 3.dp.toPx()), 2.dp.toPx())
        }
    }
}
