package com.modelist.app

import android.graphics.Bitmap
import android.graphics.Canvas
import androidx.activity.ComponentActivity
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.padding
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.key
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onNodeWithContentDescription
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.onRoot
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performScrollTo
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
import com.modelist.cekirdek.Izin
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Tarih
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

    @Composable private fun Sekme(k: Kayitlar, ilk: Sekme, hat: Hat? = Hat.Canli, yeni: Yeni? = null, simdi: LocalDateTime = this.simdi) = Sekmeler(k, hat, yeni, {}, {}, {}, { _, _ -> }, ilk, simdi)

    @Test fun bugun() = ciz("10-bugun") { Sekme(k, Sekme.Bugun) }
    @Test fun bugunKoyu() = ciz("11-bugun-koyu", true) { Sekme(k, Sekme.Bugun) }
    @Test fun bugunEski() = ciz("12-bugun-cevap-yok") { Sekme(paketli(), Sekme.Bugun, Hat.CevapYok, Yeni(Surum("3.4.1", "", 1, "")), simdi.plusDays(1)) }
    @Test fun bugunBagsiz() = ciz("13-bugun-bagsiz") { Sekme(k, Sekme.Bugun, null) }
    @Test fun takvim() { ciz("20-takvim") { Sekme(k, Sekme.Takvim) }; c.onNodeWithText("Aralık 2026").performClick(); cek("22-yil") }
    @Test fun takvimKoyu() = ciz("21-takvim-koyu", true) { Sekme(k, Sekme.Takvim) }
    // İzin: örnek paketin 23 Aralık'a kadarki kısmı üstüne burada işaretlenen günler
    private fun paketli(vararg ek: String): Kayitlar {
        val satirlar = File("../cekirdek/src/test/resources/ornek.txt").readText().split("\r\n").filter { s -> s.isNotEmpty() && s != "son=tamam" && !(s.matches(Regex("(izin|gun)=202.*")) && s.substringAfter('=').take(10) > "2026-12-23") }
        return Kayitlar.BOS.birlestir((satirlar + ek + "son=tamam").joinToString("\r\n"), "1", 100)!!
    }
    private fun izinli(k: Kayitlar, vararg gun: LocalDate) = gun.fold(k) { a, g -> a.izinle(g, Izin.IZINLI, simdi) }
    private val gun24 = LocalDate.of(2026, 12, 24)
    @Test fun izinBugun() = ciz("14-izin-bugun") { Sekme(paketli("izin=2026-12-24|1|2026-12-24T08:00:00", "gun=2026-12-24|0|7200|1"), Sekme.Bugun, simdi = gun24.atTime(9, 5)) }
    @Test fun izinBekleyen() = ciz("15-izin-bekleyen") { Sekme(izinli(paketli(), gun24, LocalDate.of(2026, 12, 25)).let { it.izinUlasti(it.bekleyen, 5) }, Sekme.Bugun, Hat.CevapYok, simdi = gun24.atTime(8, 5)) }
    @Test fun izinliDegil() = ciz("16-iste-degilim") { Sekme(paketli(), Sekme.Bugun, Hat.CevapYok, simdi = gun24.atTime(8, 5)) }
    @Test fun izinErken() = ciz("18-izin-erken") { Sekme(izinli(paketli(), LocalDate.of(2026, 12, 23)).izinUlasti(emptyMap(), 5), Sekme.Bugun) }
    @Test fun izinKoyu() = ciz("17-izin-koyu", true) { Sekme(izinli(paketli(), gun24), Sekme.Bugun, Hat.CevapYok, simdi = gun24.atTime(8, 5)) }
    @Test fun izinTakvim() {
        var a by mutableStateOf(paketli())
        ciz("23-izin-sec") { Sekmeler(a, Hat.CevapYok, null, {}, {}, {}, { g, d -> a = a.izinle(g, d, simdi).let { it.izinUlasti(it.bekleyen, 5) } }, Sekme.Takvim, simdi) }
        c.onNodeWithContentDescription("31 Aralık Perşembe").performClick(); cek("23-izin-sec")
        c.onNodeWithText("İzinli işaretle").performClick(); cek("24-izin-tek")
        repeat(3) { c.onNodeWithContentDescription("Bir gün daha").performClick() }; cek("25-izin-uzun")
        c.onNodeWithContentDescription("Sonraki").performClick(); cek("26-izin-ocak")
        c.onNodeWithContentDescription("7 Ocak Perşembe, izinli").assertDoesNotExist(); c.onNodeWithContentDescription("6 Ocak Çarşamba, izinli").performClick(); c.onNodeWithText("Kaldır").performClick(); cek("27-izin-kaldirildi")
        c.onNodeWithText("Ocak 2027").performClick(); c.onNodeWithContentDescription("Önceki").performClick(); cek("28-izin-yil")
    }
    /** Ekrana bakılırken yeni kayıt gelince ekran bir kez çizilir, durmadan yeniden çizilmez (waitForIdle beklemekten vazgeçerdi). */
    @Test fun izinKayitGelince() {
        var a by mutableStateOf(paketli())
        var sekme by mutableStateOf(Sekme.Bugun)
        c.setContent { Tema { key(sekme) { Sekmeler(a, Hat.Canli, null, {}, {}, {}, { _, _ -> }, sekme, simdi) } } }
        for (s in Sekme.entries) { sekme = s; c.waitForIdle(); repeat(2) { a = izinli(a, gun24.plusDays(it.toLong())); c.waitForIdle() } }
    }
    @Test fun izinKayitli() {
        val g22 = LocalDate.of(2026, 12, 22)
        ciz("29-izin-kayitli") { Sekme(izinli(paketli(), g22), Sekme.Takvim) }
        c.onNodeWithContentDescription(Tarih.uzun(g22), substring = true).performClick(); cek("29-izin-kayitli")
        c.onNodeWithText("Bu kayıt benim değil").performClick(); cek("29-izin-sil")
    }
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
    @Test @Config(sdk = [34], qualifiers = "w360dp-h640dp-xhdpi", fontScale = 1.3f) fun kucukIzin() = ciz("62-kucuk-izin") { Sekme(izinli(paketli(), gun24), Sekme.Bugun, Hat.CevapYok, simdi = gun24.atTime(8, 5)) }
    @Test @Config(sdk = [34], qualifiers = "w360dp-h640dp-xhdpi", fontScale = 1.3f) fun kucukIzinTakvim() {
        ciz("63-kucuk-izin-takvim") { Sekme(izinli(paketli(), gun24, gun24.plusDays(1)), Sekme.Takvim, Hat.CevapYok, simdi = gun24.atTime(8, 5)) }
        c.onNodeWithText("Kaldır").performScrollTo(); cek("63-kucuk-izin-takvim")
    }
    @Test @Config(sdk = [34], qualifiers = "w360dp-h640dp-xhdpi", fontScale = 1.3f) fun kucukRapor() = ciz("61-kucuk-gun") { Sekme(k, Sekme.Rapor) }
}
