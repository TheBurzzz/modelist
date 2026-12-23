package com.modelist.app.ui

import androidx.compose.foundation.LocalIndication
import androidx.compose.foundation.isSystemInDarkTheme
import androidx.compose.foundation.text.BasicText
import androidx.compose.material3.ripple
import androidx.compose.runtime.Composable
import androidx.compose.runtime.CompositionLocalProvider
import androidx.compose.runtime.Immutable
import androidx.compose.runtime.ReadOnlyComposable
import androidx.compose.runtime.staticCompositionLocalOf
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.LineHeightStyle
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.em
import androidx.compose.ui.unit.sp

/** Renkler bilgisayardakiyle aynı (Renk.cs); koyu ekran telefonun ayarına uyar. */
@Immutable
class Renkler(
    val zemin: Color, val kart: Color, val kenar: Color, val oluk: Color,
    val murekkep: Color, val soluk: Color, val silik: Color,
    /** Yazı ve çizgi için; [dolgu] üstüne beyaz yazılan yer. */
    val vurgu: Color, val dolgu: Color, val halkaBas: Color, val acik: Color, val orta: Color, val ortaYazi: Color,
    val isRengi: Color, val digerRengi: Color,
    val iyi: Color, val iyiAcik: Color, val uyari: Color, val uyariAcik: Color, val uyariCizgi: Color,
    val yesilIsik: Color, val kirmiziIsik: Color,
)

private val Gunduz = Renkler(
    zemin = Color(0xFFF3F7F8), kart = Color.White, kenar = Color(0xFFDAE5E7), oluk = Color(0xFFDFEAEB),
    murekkep = Color(0xFF10262C), soluk = Color(0xFF546A71), silik = Color(0xFF93A5AA),
    vurgu = Color(0xFF0B7F80), dolgu = Color(0xFF0B7F80), halkaBas = Color(0xFF22C4B6), acik = Color(0xFFE2F3F2), orta = Color(0xFFA9DDD8), ortaYazi = Color(0xFF086668),
    isRengi = Color(0xFF8FB0B6), digerRengi = Color(0xFFBDCFD3),
    iyi = Color(0xFF15803D), iyiAcik = Color(0xFFE3F5E9), uyari = Color(0xFFB45309), uyariAcik = Color(0xFFFDF0DC), uyariCizgi = Color(0xFFE0A458),
    yesilIsik = Color(0xFF2FC93F), kirmiziIsik = Color(0xFFFF3830),
)

private val Gece = Renkler(
    zemin = Color(0xFF0E1C20), kart = Color(0xFF16292E), kenar = Color(0xFF274046), oluk = Color(0xFF203A40),
    murekkep = Color(0xFFE6F0F1), soluk = Color(0xFF9DB3B8), silik = Color(0xFF67808A),
    vurgu = Color(0xFF3CC8BE), dolgu = Color(0xFF0E8686), halkaBas = Color(0xFF2FD6C8), acik = Color(0xFF17393C), orta = Color(0xFF256466), ortaYazi = Color(0xFFA5E3DD),
    isRengi = Color(0xFF5D7E86), digerRengi = Color(0xFF3F585F),
    iyi = Color(0xFF6FD08C), iyiAcik = Color(0xFF173524), uyari = Color(0xFFF2AE62), uyariAcik = Color(0xFF3A2B17), uyariCizgi = Color(0xFFC58A41),
    yesilIsik = Color(0xFF4AE64A), kirmiziIsik = Color(0xFFFF4D45),
)

private val LocalRenk = staticCompositionLocalOf { Gunduz }
val Renk: Renkler @Composable @ReadOnlyComposable get() = LocalRenk.current

@Composable
fun Tema(koyu: Boolean = isSystemInDarkTheme(), icerik: @Composable () -> Unit) {
    val r = if (koyu) Gece else Gunduz
    CompositionLocalProvider(LocalRenk provides r, LocalIndication provides ripple(color = r.murekkep), content = icerik)
}

/** Rakamlar eşit genişlikte ki sayaç yürürken yazı oynamasın. */
fun yaziBicimi(boy: TextUnit, renk: Color, kalin: Boolean = false, hiza: TextAlign = TextAlign.Start) = TextStyle(
    color = renk, fontSize = boy, fontWeight = if (kalin) FontWeight.SemiBold else FontWeight.Normal, textAlign = hiza, lineHeight = 1.32.em,
    lineHeightStyle = LineHeightStyle(LineHeightStyle.Alignment.Center, LineHeightStyle.Trim.None), fontFeatureSettings = "tnum",
)

/** [sabit]: kutunun içine sığması gereken yazı, telefonun yazı boyu ayarıyla büyümez. */
@Composable
fun Yazi(metin: String, boy: Int, modifier: Modifier = Modifier, renk: Color = Renk.murekkep, kalin: Boolean = false, hiza: TextAlign = TextAlign.Start, satir: Int = Int.MAX_VALUE, sabit: Boolean = false) {
    val b = if (sabit) with(LocalDensity.current) { boy.dp.toSp() } else boy.sp
    BasicText(metin, modifier, yaziBicimi(b, renk, kalin, hiza), maxLines = satir, overflow = TextOverflow.Ellipsis)
}
