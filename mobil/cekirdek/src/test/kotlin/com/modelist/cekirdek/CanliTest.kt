package com.modelist.cekirdek

import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.cancelAndJoin
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import kotlinx.coroutines.runBlocking
import kotlinx.coroutines.withTimeoutOrNull
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeTrue
import org.junit.Test
import java.io.File
import java.nio.file.Files
import java.time.LocalDate
import java.util.concurrent.LinkedBlockingQueue
import java.util.concurrent.TimeUnit
import kotlin.concurrent.thread

/**
 * Bilgisayar tarafının gerçek koduyla (test/telefon) konuşur. Yalnız istenince çalışır:
 *   MODELIST_CANLI="<Telefon.Deneme.dll> <sunucu>" ./gradlew :cekirdek:test --tests '*CanliTest'
 */
class CanliTest {
    private val ayar = System.getProperty("canli").orEmpty().split(' ').filter { it.isNotEmpty() }

    private inner class Bilgisayar(klasor: File) {
        val ornek = File.createTempFile("ornek", ".txt").apply { writeText(CanliTest::class.java.getResource("/ornek.txt")!!.readText()) }
        val surec: Process = ProcessBuilder(System.getenv("DOTNET") ?: "dotnet", ayar[0], klasor.path, ornek.path).redirectErrorStream(true).start()
        val satirlar = LinkedBlockingQueue<String>()
        init { thread(isDaemon = true) { surec.inputStream.bufferedReader().forEachLine { println("  bilgisayar: ${it.take(60)}"); satirlar.add(it) } } }
        fun komut(s: String) { surec.outputStream.write("$s\n".toByteArray()); surec.outputStream.flush() }
        fun bekle(bas: String): String { while (true) { val s = satirlar.poll(30, TimeUnit.SECONDS) ?: error("$bas gelmedi"); if (s.startsWith(bas)) return s } }
    }

    @Test fun uctanUca() = runBlocking(Dispatchers.Default) {
        assumeTrue(ayar.size == 2)
        val klasor = Files.createTempDirectory("modelist").toFile()
        val bugun = LocalDate.of(2026, 12, 23)
        var pc = Bilgisayar(klasor)
        pc.komut("karekod")
        val anahtar = Anahtar.oku(pc.bekle("karekod ").substring(8))!!
        var k = Kayitlar.BOS
        var kaldirildi = false
        val e = Esitleyici(anahtar, "Galaxy Deneme", Ntfy(ayar[1]), { k }, { k = it }, { kaldirildi = true })
        suspend fun olsun(ne: String, sn: Int, kosul: () -> Boolean) {
            val t = System.nanoTime()
            val oldu = withTimeoutOrNull(sn * 1000L) { while (!kosul()) delay(50); true }
            println("$ne: ${if (oldu == true) "${(System.nanoTime() - t) / 1_000_000} ms" else "OLMADI"}  hat=${e.hat.value} gün=${k.gunler.size} bugün=${k.saniye(bugun)} ışık=${k.kalipta} tam=${k.tamGun}")
            assertTrue(ne, oldu == true)
        }
        delay(1500)
        var izle = launch { e.izle() }
        olsun("ilk aktarım", 20) { e.hat.value == Hat.Canli }
        val ilk = k.saniye(bugun)
        val ornek = Kayitlar.oku(CanliTest::class.java.getResource("/ornek.txt")!!.readText())
        assertEquals(ornek.gunler, k.gunler)
        assertEquals(ornek.goz.keys, k.goz.keys)
        assertEquals(bugun, k.tamGun)
        pc.bekle("bağlı=True Galaxy Deneme")
        delay(3500)
        pc.komut("ekle 120"); pc.komut("isik 1")
        olsun("ışık yandı", 10) { k.kalipta && k.saniye(bugun) == ilk + 120 }
        delay(3500)
        pc.komut("isik 0")
        olsun("ışık söndü", 10) { !k.kalipta }
        izle.cancelAndJoin()

        // uygulama kapalı, bilgisayar kapanırken son hâlini bırakır; arka planda yalnız sunucuya bakılır
        pc.komut("ekle 100"); pc.komut("kapat"); pc.bekle("kapandı")
        e.sonuncu()
        olsun("bilgisayar kapalıyken son hâli", 5) { k.saniye(bugun) == ilk + 220 }
        izle = launch { e.izle() }
        olsun("bilgisayar yok", 25) { e.hat.value == Hat.CevapYok }

        // ertesi gün bilgisayar açılır, eşleşme durur; dünü ve bugünü kendiliğinden yollar
        pc = Bilgisayar(klasor)
        pc.komut("gun")
        olsun("bilgisayar açıldı", 25) { e.hat.value == Hat.Canli && k.tamGun == bugun.plusDays(1) }
        assertEquals(60, k.saniye(bugun.plusDays(1)))
        // ekrana bakılırken kapanırsa beklemeden görünür
        delay(3500)
        pc.komut("isik 1")
        olsun("ışık yine yandı", 10) { k.kalipta }
        pc.komut("kapat")
        olsun("gözünün önünde kapandı", 5) { e.hat.value == Hat.CevapYok && k.kapandi && !k.kalipta }

        // bağlantı bilgisayardan kaldırılır
        pc = Bilgisayar(klasor)
        olsun("yeniden açıldı", 25) { e.hat.value == Hat.Canli && !k.kapandi }
        pc.komut("kaldir")
        olsun("bağlantı kaldırıldı", 10) { kaldirildi }
        izle.cancelAndJoin()

        // telefondan kaldırılan bağlantıyı bilgisayar da bırakır
        pc.komut("karekod")
        val a2 = Anahtar.oku(pc.bekle("karekod ").substring(8))!!
        assertTrue(a2.konu != anahtar.konu)
        val e2 = Esitleyici(a2, "Galaxy Deneme", Ntfy(ayar[1]), { k }, { k = it })
        izle = launch { e2.izle() }
        pc.bekle("bağlı=True")
        izle.cancelAndJoin()
        e2.kaldir()
        pc.bekle("bağlı=False")
        pc.komut("oldur")
    }
}
