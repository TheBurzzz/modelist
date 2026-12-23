package com.modelist.cekirdek

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.LocalDate
import java.time.LocalDateTime

class BugunTest {
    private val bugun = LocalDate.of(2026, 12, 23)      // çarşamba

    /** "gün:dakika" listesinden kayıt; hedef iki saat. */
    private fun kayit(gunler: String, ek: String = "") = Kayitlar.oku(
        "an=2026-12-23T14:20:00\nhedefdk=120\nogle=12:00\nissonu=18:00\n$ek" +
            gunler.split(' ').filter { it.isNotEmpty() }.joinToString("") { val (g, dk) = it.split(':'); "gun=2026-12-$g|${dk.toInt() * 60}|7200|0|0\n" },
    )

    private fun hal(k: Kayitlar, sn: Int, saat: String, kalipta: Boolean = false) =
        BugunHali(k, bugun, sn, LocalDateTime.parse("2026-12-23T$saat:00")).canli(kalipta).let { "${it.baslik} ${it.metin}" }

    @Test fun durumSozleri() {
        val k = kayit("21:130 22:125")
        assertEquals("Kalıptasın Halka 10:36'da kapanır.", hal(k, 84 * 60, "10:00", true))
        assertEquals("Kalıptasın Halkaya 1 sa 50 dk var.", hal(k, 600, "17:00", true))        // iş sonunu geçer
        assertEquals("Kalıptasın ", hal(k, 7300, "17:00", true))
        assertEquals("Öğle arası Halkaya 1 sa 50 dk var.", hal(k, 600, "12:29"))
        assertEquals("İş bitti Halkaya 1 sa 50 dk var.", hal(k, 600, "18:00"))
        assertEquals("İş bitti Eline sağlık.", hal(k, 7200, "18:05"))
        assertEquals("Bugünkü kalıp tamam Göz yine seni izliyor.", hal(k, 7200, "15:00"))
        assertEquals("Kalıpta değilsin Şimdi dönersen halka 16:50'de kapanır.", hal(k, 600, "15:00"))
        assertEquals("Otur, ilk çizgiyi çek. Gerisi gelir.", hal(k, 0, "09:00"))
        assertEquals("Dün halka açık kaldı. Bugün kapatırsan zincir kopmaz.", hal(kayit("21:130 22:60"), 0, "09:00"))
        assertEquals("Zincir kırıldı. Olur. Çizdiğin 4 sa duruyor. Bugün yeni zincir.", hal(kayit("18:130 21:50 22:60"), 0, "09:00"))
        assertEquals("Bugün iş günü değil. Çizersen o da halka olur.", hal(kayit("22:125", "gun=2026-12-23|0|7200|1\n"), 0, "09:00"))
    }

    @Test fun halkaPaketGelmedenKapanir() {
        val k = kayit("21:130 22:125 23:119")
        val once = BugunHali(k, bugun, 7199, LocalDateTime.parse("2026-12-23T14:20:00"))
        assertFalse(once.kapandi); assertEquals(2, once.z.say(bugun)); assertEquals("1 dk kaldı", once.halkaAlti)
        val sonra = BugunHali(k, bugun, 7260, LocalDateTime.parse("2026-12-23T14:21:01"))
        assertTrue(sonra.kapandi); assertEquals(3, sonra.z.say(bugun)); assertEquals("halka tamam", sonra.halkaAlti); assertEquals("+1 dk", sonra.fazla)
        assertEquals("hedef 2 sa", BugunHali(k, bugun, 0, LocalDateTime.parse("2026-12-23T08:21:01")).halkaAlti)
    }

    @Test fun eskiBilgi() {
        fun s(simdi: String, hat: Hat?) = BugunHali(kayit("22:125"), bugun, 0, LocalDateTime.parse(simdi)).eski(hat).let { "${it.baslik} ${it.metin}" }
        assertEquals("Son bilgi 14:20 Bilgisayar kapalı ya da internete bağlı değil.", s("2026-12-23T19:00:00", Hat.CevapYok))
        assertEquals("Bilgisayardaki Modelist kapandı.", BugunHali(kayit("22:125", "kapandi=1\n"), bugun, 0, LocalDateTime.parse("2026-12-23T19:00:00")).eski(Hat.CevapYok).metin)
        assertEquals("Son bilgi dün 14:20 Telefonda internet yok.", s("2026-12-24T07:00:00", Hat.InternetYok))
        assertEquals("Son bilgi 23 Aralık 14:20 Bilgisayara bağlı değil.", s("2026-12-27T07:00:00", null))
    }

    @Test fun birlestirme() {
        val tam = "paket=1\nan=2026-12-22T18:01:00\nbas=0001-01-01\nkalipta=0\nsn=7500\nhedefdk=120\ngun=2026-12-21|7800|7200|0|520\ngun=2026-12-22|7500|7200|0|515\nson=tamam\n"
        val a = Kayitlar.BOS.birlestir(tam, "m1", 100)!!
        assertEquals(LocalDate.of(2026, 12, 22), a.tamGun); assertEquals(2, a.gunler.size); assertEquals("m1", a.mesaj)
        // Ertesi gün yalnız dün ve bugün gelir; dün silinen kayıt telefondan da silinir
        val b = a.birlestir("paket=1\nan=2026-12-23T10:00:00\nbas=2026-12-22\nkalipta=1\nsn=600\nhedefdk=135\ngun=2026-12-23|600|8100|0|530\nson=tamam\n", "m2", 200)!!
        assertEquals(bugun, b.tamGun); assertEquals(setOf(LocalDate.of(2026, 12, 21), bugun), b.gunler.keys); assertEquals(135, b.hedefDk); assertTrue(b.kalipta)
        // Arada görülmemiş gün kalırsa tam sayılmaz, eskisinden yeniden istenir
        val c = a.birlestir("paket=1\nan=2026-12-28T10:00:00\nbas=2026-12-25\nkalipta=0\nsn=0\ngun=2026-12-28|0|7200|0|530\nson=tamam\n", "m3", 300)!!
        assertEquals(LocalDate.of(2026, 12, 22), c.tamGun)
        // Geç gelen eski paket, yarım paket ve başka yazı hiçbir şeyi değiştirmez
        assertSame(b, b.birlestir(tam, "m0", 150)); assertNull(b.birlestir(tam.removeSuffix("son=tamam\n"), "m4", 400)); assertNull(b.birlestir("merhaba", "m5", 400))
        assertEquals(b.yaz(), Kayitlar.oku(b.yaz()).yaz())
        assertTrue(Kayitlar.kaldirildi("paket=1\r\nkaldir=1\r\nson=tamam\r\n")); assertFalse(Kayitlar.kaldirildi(tam))
    }

    @Test fun tarihler() {
        assertEquals("23 Aralık Çarşamba", Tarih.uzun(bugun)); assertEquals("Aralık 2026", Tarih.ayYil(bugun))
        assertEquals("21–27 Aralık", Tarih.aralik(LocalDate.of(2026, 12, 21), LocalDate.of(2026, 12, 27)))
        assertEquals("28 Ara – 3 Oca", Tarih.aralik(LocalDate.of(2026, 12, 28), LocalDate.of(2027, 1, 3)))
    }
}
