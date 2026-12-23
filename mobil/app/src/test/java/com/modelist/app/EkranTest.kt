package com.modelist.app

import android.graphics.Bitmap
import android.graphics.Canvas
import androidx.activity.ComponentActivity
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.onRoot
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performTouchInput
import androidx.compose.ui.unit.dp
import com.modelist.app.guncelleme.Surum
import com.modelist.app.ui.AyarEkrani
import com.modelist.app.ui.BaglanEkrani
import com.modelist.app.ui.BekleEkrani
import com.modelist.app.ui.RaporEkrani
import com.modelist.app.ui.Renk
import com.modelist.app.ui.Sekme
import com.modelist.app.ui.Sekmeler
import com.modelist.app.ui.Tema
import com.modelist.cekirdek.Donem
import com.modelist.cekirdek.Hat
import com.modelist.cekirdek.Kayitlar
import org.junit.Assume.assumeTrue
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import java.io.File
import java.time.LocalDate
import java.time.LocalDateTime

/**
 * Ekranları uydurma kayıtlarla çizip resme alır:
 *   MODELIST_EKRANLAR=/tmp/ekranlar ./gradlew :app:testDebugUnitTest
 */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [34], qualifiers = "w412dp-h892dp-xxhdpi")
class EkranTest {
    @get:Rule val c = createAndroidComposeRule<ComponentActivity>()
    private val klasor = System.getProperty("ekranlar").orEmpty()
    private val k by lazy { Kayitlar.oku(File("../cekirdek/src/test/resources/ornek.txt").readText()) }
    private val simdi = LocalDateTime.of(2026, 12, 23, 14, 20, 30)

    private fun ciz(ad: String, koyu: Boolean = false, icerik: @Composable () -> Unit) {
        assumeTrue(klasor.isNotEmpty())
        c.setContent { Tema(koyu) { Box(Modifier.fillMaxSize().background(Renk.zemin).padding(top = 36.dp, bottom = 16.dp)) { icerik() } } }
        cek(ad)
    }

    private fun cek(ad: String) {
        c.waitForIdle()
        File(klasor).mkdirs()
        val v = c.activity.window.decorView
        val b = Bitmap.createBitmap(v.width, v.height, Bitmap.Config.ARGB_8888)
        c.runOnUiThread { v.draw(Canvas(b)) }
        File(klasor, "$ad.png").outputStream().use { b.compress(Bitmap.CompressFormat.PNG, 100, it) }
    }

    @Composable private fun Sekme(k: Kayitlar, ilk: Sekme, hat: Hat? = Hat.Canli, yeni: Yeni? = null, simdi: LocalDateTime = this.simdi) = Sekmeler(k, hat, yeni, {}, {}, {}, ilk, simdi)

    @Test fun bugun() = ciz("10-bugun") { Sekme(k, Sekme.Bugun) }
    @Test fun bugunKoyu() = ciz("11-bugun-koyu", true) { Sekme(k, Sekme.Bugun) }
    @Test fun bugunEski() = ciz("12-bugun-cevap-yok") { Sekme(k, Sekme.Bugun, Hat.CevapYok, Yeni(Surum("3.4.1", "", 1, "")), simdi.plusDays(1)) }
    @Test fun bugunBagsiz() = ciz("13-bugun-bagsiz") { Sekme(k, Sekme.Bugun, null) }
    @Test fun takvim() { ciz("20-takvim") { Sekme(k, Sekme.Takvim) }; c.onNodeWithText("Aralık 2026").performClick(); cek("22-yil") }
    @Test fun takvimKoyu() = ciz("21-takvim-koyu", true) { Sekme(k, Sekme.Takvim) }
    @Test fun gun() {
        ciz("30-gun") { Sekme(k, Sekme.Rapor) }
        c.onRoot().performTouchInput { down(Offset(width * 0.42f, height * 0.355f)); up() }
        cek("31-gun-okunan")
    }
    @Test fun gunDiger() = ciz("32-gun-diger") { RaporEkrani(k, Donem.Gun, LocalDate.of(2026, 12, 21), {}, {}, true) }
    @Test fun gunKoyu() = ciz("33-gun-koyu", true) { RaporEkrani(k, Donem.Gun, LocalDate.of(2026, 12, 22), {}, {}) }
    @Test fun hafta() = ciz("40-hafta") { RaporEkrani(k, Donem.Hafta, null, {}, {}) }
    @Test fun gecenHafta() = ciz("41-gecen-hafta") { RaporEkrani(k, Donem.Hafta, LocalDate.of(2026, 12, 14), {}, {}, true, simdi.toLocalDate()) }
    @Test fun ay() = ciz("42-ay") { RaporEkrani(k, Donem.Ay, null, {}, {}) }
    @Test fun ayKoyu() = ciz("43-ay-koyu", true) { RaporEkrani(k, Donem.Ay, null, {}, {}) }
    @Test fun baglan() = ciz("01-baglan") { BaglanEkrani {} }
    @Test fun baglanKoyu() = ciz("02-baglan-koyu", true) { BaglanEkrani {} }
    @Test fun bekle() = ciz("03-bekle") { BekleEkrani(Hat.CevapYok, {}, {}) }
    @Test fun ayar() = ciz("50-ayar") { AyarEkrani(k, Hat.Canli, null, {}, {}, {}, {}, simdi) }
    @Test fun ayarKoyu() = ciz("51-ayar-koyu", true) { AyarEkrani(k, Hat.CevapYok, Yeni(Surum("3.4.1", "", 1, ""), 42), {}, {}, {}, {}, simdi) }

    /** README'deki resim: bilgisayarın önizlemesiyle aynı örnek kayıtlar (Modelist.exe /onizleme klasörü, telefon-paketi.txt). */
    private fun tanitim(ad: String, koyu: Boolean, ilk: Sekme, basla: (() -> Unit)? = null) {
        val dosya = File(klasor, "telefon-paketi.txt")
        assumeTrue(dosya.exists())
        val o = Kayitlar.BOS.birlestir(dosya.readText(), "1", simdi.toEpochSecond(java.time.ZoneId.systemDefault().rules.getOffset(simdi)))!!
        ciz(ad, koyu) { Sekme(o, ilk, simdi = o.an!!) }
        if (basla != null) { basla(); cek(ad) }
    }

    @Test fun tanitimBugun() = tanitim("90-tanitim-bugun", false, Sekme.Bugun)
    @Test fun tanitimTakvim() = tanitim("91-tanitim-takvim", false, Sekme.Takvim)
    @Test fun tanitimGun() = tanitim("92-tanitim-gun", false, Sekme.Rapor) { c.onNodeWithContentDescription("Önceki").performClick() }
    @Test fun tanitimHafta() = tanitim("93-tanitim-hafta", true, Sekme.Rapor) { c.onNodeWithText("Hafta").performClick(); c.onNodeWithContentDescription("Önceki").performClick() }

    /** Küçük ekran ve büyük yazı: hiçbir şey kesilmemeli. */
    @Test @Config(sdk = [34], qualifiers = "w360dp-h640dp-xhdpi", fontScale = 1.3f) fun kucukBugun() = ciz("60-kucuk-bugun") { Sekme(k, Sekme.Bugun) }
    @Test @Config(sdk = [34], qualifiers = "w360dp-h640dp-xhdpi", fontScale = 1.3f) fun kucukRapor() = ciz("61-kucuk-gun") { Sekme(k, Sekme.Rapor) }
}
