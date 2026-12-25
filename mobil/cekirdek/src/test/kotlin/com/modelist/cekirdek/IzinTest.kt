package com.modelist.cekirdek

import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.LocalDate
import java.time.LocalDateTime

/** Telefonda işaretlenen izin: hemen görünür, bilgisayar öğrenene kadar bekler, en son yapılan geçerlidir. */
class IzinTest {
    private fun g(gun: Int, ay: Int = 12) = LocalDate.of(2026, ay, gun)
    private fun s(saat: String, gun: Int = 25) = LocalDateTime.parse("2026-12-${gun}T$saat")
    private fun p(an: String, bas: String, vararg s: String, bilir: Boolean = true) = "paket=1\r\n" + (if (bilir) "bilir=izin\r\n" else "") + "an=$an\r\nbas=$bas\r\nkalipta=0\r\nsn=0\r\nhedefdk=120\r\n" + s.joinToString("") { "$it\r\n" } + "son=tamam\r\n"
    private val yer22 = arrayOf("gun=2026-12-22|7300|7200|0|520", "yer=2026-12-22|K|p|7300|Gerber, kalıp", "serit=2026-12-22|520+120:0")
    private val yer23 = arrayOf("gun=2026-12-23|1800|7200|0|515", "gozsayi=2026-12-23|2", "yer=2026-12-23|K|p|1800|Gerber, kalıp", "serit=2026-12-23|515+30:0")
    private val ilk = Kayitlar.BOS.birlestir(p("2026-12-24T17:58:00", "0001-01-01", *yer22, *yer23, "gun=2026-12-24|7300|7200|0|530"), "a", 10)!!

    @Test fun hemenGorunurVeBekler() {
        val k = ilk.izinle(g(31), Izin.IZINLI, s("10:48:00"))
        assertTrue(k.izinli(g(31))); assertFalse(Zincir(k).zorunlu(g(31))); assertEquals("2026-12-31|1|2026-12-25T10:48:00", k.bekleyen.values.single().yaz())
        assertFalse(ilk.izinli(g(31)))
        // saklanır, geri okunur; başka hiçbir şey değişmez
        val y = Kayitlar.oku(k.yaz())
        assertEquals(k.bekleyen, y.bekleyen); assertEquals(k.gunler, y.gunler); assertEquals(k.yaz(), y.yaz()); assertEquals(ilk.goz.keys, y.goz.keys); assertEquals(ilk.tamGun, y.tamGun)
        // bağlantı yenilenince de durur
        assertEquals(k.bekleyen, k.bastan().bekleyen)
        // kaldırınca gün de kalkar ama kaldırıldığı bilgisayara gider
        val kalk = k.izinle(g(31), Izin.YOK, s("10:48:00"))
        assertFalse(kalk.izinli(g(31))); assertFalse(g(31) in kalk.gunler); assertEquals("2026-12-31|0|2026-12-25T10:48:01", kalk.bekleyen.values.single().yaz())
    }

    @Test fun bilgisayarOgreninceBeklemez() {
        val k = ilk.izinle(g(31), Izin.IZINLI, s("10:48:00")).izinle(g(30), Izin.IZINLI, s("10:49:00"))
        // daha öğrenmeden giden paket: işaret telefonda durur
        val bilmiyor = k.birlestir(p("2026-12-25T10:48:30", "2026-12-24", "gun=2026-12-24|7300|7200|0|530"), "b", 20)!!
        assertEquals(k.bekleyen, bilmiyor.bekleyen); assertTrue(bilmiyor.izinli(g(31)))
        // birini öğrendi
        val biri = bilmiyor.birlestir(p("2026-12-25T10:49:00", "2026-12-24", "gun=2026-12-24|7300|7200|0|530", "gun=2026-12-31|0|7200|1", "izin=2026-12-31|1|2026-12-25T10:48:00"), "c", 30)!!
        assertEquals(setOf(g(30)), biri.bekleyen.keys); assertTrue(biri.izinli(g(31)) && biri.izinli(g(30)))
        // sonradan bilgisayardan kaldırıldı: telefondaki daha eski işaret geri gelmez
        val kalkti = k.birlestir(p("2026-12-25T11:00:00", "2026-12-24", "izin=2026-12-30|0|2026-12-25T10:55:00", "izin=2026-12-31|0|2026-12-25T10:55:00"), "d", 40)!!
        assertTrue(kalkti.bekleyen.isEmpty()); assertFalse(kalkti.izinli(g(31)))
        // bilgisayardaki daha eskiyse telefondaki bekler
        val eski = k.birlestir(p("2026-12-25T11:00:00", "2026-12-24", "izin=2026-12-31|0|2026-12-25T10:40:00"), "d", 40)!!
        assertEquals(2, eski.bekleyen.size); assertTrue(eski.izinli(g(31)))
        // bilgisayarda konan işaretten sonra telefonda yapılan, telefonun saati geri olsa da sonradır
        assertEquals("2026-12-31|0|2026-12-25T10:48:01", biri.izinle(g(31), Izin.YOK, s("09:00:00")).bekleyen[g(31)]!!.yaz())
    }

    @Test fun kayitliGun() {
        // Dün erken çıkmış: süre durur, gün kaçan sayılmaz
        val k = ilk.izinle(g(23), Izin.IZINLI, s("10:00:00"))
        assertEquals(1800, k.saniye(g(23))); assertEquals(515, k.gunler[g(23)]!!.gelis); assertEquals(2, k.gunler[g(23)]!!.gozSayisi); assertTrue(Izinler(k, Zincir(k)).kayitVar(g(23))); assertFalse(Zincir(k).kacan(g(23), g(25)))
        // Kayıt onun değilmiş: hemen kalkar, bilgisayara da öyle gider
        val sil = k.izinle(g(23), Izin.KAYIT_SILINDI, s("10:01:00"))
        assertEquals(0, sil.saniye(g(23))); assertTrue(sil.izinli(g(23))); assertNull(sil.goz[g(23)]); assertEquals("2026-12-23|2|2026-12-25T10:01:00", sil.bekleyen[g(23)]!!.yaz())
        // Bilgisayar öğrendi; paket o günden sonra başlasa da silinen gün telefonda geri gelmez
        val b = sil.birlestir(p("2026-12-25T10:02:00", "2026-12-24", "gun=2026-12-24|7300|7200|0|530", "izin=2026-12-23|2|2026-12-25T10:01:00"), "b", 20)!!
        assertTrue(b.bekleyen.isEmpty()); assertEquals(0, b.saniye(g(23))); assertTrue(b.izinli(g(23))); assertNull(b.goz[g(23)]); assertEquals(7300, b.saniye(g(22)))
        assertEquals(b.gunler, Kayitlar.oku(b.yaz()).gunler)
        // bilgisayardan eski bir günün izni kaldırıldı
        val kalkti = b.birlestir(p("2026-12-25T10:05:00", "2026-12-24", "izin=2026-12-23|0|2026-12-25T10:04:00"), "c", 30)!!
        assertFalse(kalkti.izinli(g(23))); assertFalse(g(23) in kalkti.gunler)
    }

    @Test fun bugununSuresi() {
        val k = ilk.birlestir(p("2026-12-25T10:00:00", "2026-12-24", "gun=2026-12-25|600|7200|0|515").replace("sn=0", "sn=640"), "b", 20)!!
        assertEquals(640, k.izinle(g(25), Izin.IZINLI, s("10:01:00")).sn)
        assertEquals(0, k.izinle(g(25), Izin.KAYIT_SILINDI, s("10:01:00")).sn)       // bilgisayar daha öğrenmese de ekranda durmaz
    }

    @Test fun ulasma() {
        val k = ilk.izinle(g(31), Izin.IZINLI, s("10:48:00"))
        assertEquals(0L, k.izinGitti)
        val gitti = k.izinUlasti(k.bekleyen, 500)
        assertEquals(500L, gitti.izinGitti); assertEquals(500L, Kayitlar.oku(gitti.yaz()).izinGitti)
        // arada yenisi işaretlendiyse eskisinin ulaşması yetmez
        val yeni = k.izinle(g(30), Izin.IZINLI, s("10:49:00")); assertSame(yeni, yeni.izinUlasti(k.bekleyen, 500)); assertEquals(0L, gitti.izinle(g(30), Izin.IZINLI, s("10:49:00")).izinGitti)
        // öğrenmeyen bir paket gelince ulaştığı unutulmaz
        assertEquals(500L, gitti.birlestir(p("2026-12-25T10:50:00", "2026-12-24"), "b", 20)!!.izinGitti)
    }

    @Test fun haber() {
        val yeni = ilk.birlestir(p("2026-12-25T08:00:00", "2026-12-24", "gun=2026-12-24|7300|7200|0|530"), "b", 20)!!
        val k = yeni.izinle(g(25), Izin.IZINLI, s("08:00:00")); val gitti = k.izinUlasti(k.bekleyen, 5)
        assertEquals("", izinHaberi(yeni, g(25), Hat.Canli))
        assertEquals("Bilgisayara iletiliyor.", izinHaberi(k, g(25), Hat.CevapYok)); assertEquals("Telefona internet gelince bilgisayara iletilecek.", izinHaberi(k, g(25), Hat.InternetYok))
        assertEquals("Bilgisayara iletiliyor.", izinHaberi(gitti, g(25), Hat.Canli)); assertEquals("Bilgisayar açılınca o da öğrenecek.", izinHaberi(gitti, g(25), Hat.CevapYok)); assertEquals("Bilgisayara bağlı değil, bağlanınca iletilecek.", izinHaberi(gitti, g(25), null))
        assertEquals("İşe dönüş 28 Aralık Pazartesi", izinDurumu(gitti, g(25), Hat.CevapYok).baslik)
        // bilgisayardaki sürüm daha izinden anlamıyor
        val eski = Kayitlar.BOS.birlestir(p("2026-12-25T08:00:00", "0001-01-01", *yer22, bilir = false), "a", 10)!!.izinle(g(25), Izin.IZINLI, s("08:00:00"))
        assertEquals("Bilgisayardaki Modelist'i de güncelle, izni o zaman öğrenir.", izinHaberi(eski, g(25), Hat.Canli))
    }

    @Test fun bozuk() {
        for (s in listOf("", "2026-12-31", "2026-12-31|3|2026-12-25T10:48:05", "2026-12-31||2026-12-25T10:48:05", "2026-12-31|1|2026-12-25", "x|1|2026-12-25T10:48:05", "2026-12-31|1|2026-12-25T10:48:05|")) assertNull(s, Izin.oku(s))
        assertTrue(Kayitlar.oku("bekleyen=bozuk\nson=tamam").bekleyen.isEmpty())
    }
}
