package com.modelist.cekirdek

import org.junit.Assert.assertEquals
import org.junit.Assert.assertNull
import org.junit.Assert.assertSame
import org.junit.Assert.assertTrue
import org.junit.Test
import java.time.LocalDate
import java.util.Base64

/** Bilgisayardaki hesaplarla karşılaştırma: aynı defterden aynı sonuçlar çıkmalı (test/Altin.cs yazar). */
class AltinTest {
    private fun oku(ad: String) = javaClass.getResource("/$ad")!!.readText()
    private val paket = oku("ornek.txt")
    private val k = Kayitlar.BOS.birlestir(paket, "m1", 100)!!
    private val z = Zincir(k)
    private val bugun = LocalDate.of(2026, 12, 23)
    private fun b(v: Boolean) = if (v) "1" else "0"
    private fun liste(l: List<YerSuresi>): String = l.joinToString(";") { "${it.ad},${it.tur},${b(it.site)},${it.saniye}" + (it.alt?.let { a -> "[${liste(a)}]" } ?: "") }

    private fun hesapla(satir: String): String {
        val p = satir.split('|')
        fun t(i: Int) = LocalDate.parse(p[i])
        val r: List<Any> = when (p[0]) {
            "sure" -> p[1].toInt().let { listOf(it, Sure.uzun(it), Sure.kalan(it), Sure.kisa(it), Sure.kronometre(it), Sure.toplam(it)) }
            "saatte" -> listOf(p[1], Sure.saatte(p[1].toInt()))
            "izin" -> t(1).let { val i = Izinler(k, z); listOf(it, b(k.izinli(it)), b(i.olur(it, bugun)), i.say(it), i.donus(it), i.uc(it, false) ?: "-", i.uc(it, true) ?: "-", b(i.kayitVar(it))) }
            "genel" -> listOf(k.ilk!!, z.aliskanlik, k.gunler.values.sumOf { it.saniye })
            "gun" -> t(1).let { listOf(it, k.saniye(it), k.hedef(it), b(z.zorunlu(it)), b(z.halka(it)), b(z.kacan(it, bugun)), b(z.kirildi(it, bugun)), b(z.resmiTatil(it))) }
            "zincir" -> t(1).let { val h = z.hafta(haftaBasi(it), it); listOf(it, z.say(it), z.enUzun(it), b(z.tehlikede(it)), h.first, h.second, z.gereken(it)) }
            "rapor" -> Rapor(k, z, t(1), p[2] == "1", t(3)).let { listOf(it.bas, p[2], p[3], it.son, b(it.suruyor), it.toplam, it.gunSayisi, it.halkaSayisi, it.isGunu, it.ortalama, it.oncekiOrtalama, it.hedefOrtalama, it.gidis, it.yon, it.baslik, it.aciklama, it.adim) }
            "goz" -> k.goz[t(1)]!!.let { g -> listOf(p[1], g.enUzunKalip, g.toplam(Tur::isGibi), g.toplam(Tur::disi), g.parcalar.joinToString(",") { "${it.bas}-${it.son}:${it.sira}" }) }
            "topla" -> listOf(p[1], p[2], k.gozGunu(t(1), t(2)), liste(k.topla(t(1), t(2))))
            "isler" -> listOf(p[1], p[2], liste(Yerler.internetle(k.topla(t(1), t(2)).filterNot { Tur.disi(it.tur) })))
            "anahtar" -> Anahtar.oku(p[1])!!.let { listOf(it.yazi, it.konu, it.telefonKonusu) }
            "zarf" -> listOf(Anahtar.oku("MODELIST1:AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8")!!.ac(Base64.getDecoder().decode(p[2])) ?: "AÇILMADI", p[2])
            else -> error("tanınmayan satır: $satir")
        }
        return (listOf<Any>(p[0]) + r).joinToString("|")
    }

    @Test fun bilgisayarlaAyni() {
        val satirlar = oku("beklenen.txt").split('\n').filter { it.isNotEmpty() }
        assertTrue(satirlar.size > 500)
        for (s in satirlar) assertEquals(s, hesapla(s))
    }

    @Test fun durum() {
        assertEquals("2026-12-23T16:52:10", k.an.toString())
        assertTrue(k.kalipta)
        assertEquals(k.saniye(bugun) + 35, k.sn)
        assertEquals(135, k.hedefDk); assertEquals(720, k.ogle); assertEquals(1080, k.isSonu)
        assertEquals(bugun, k.tamGun)
    }

    @Test fun saklaVeOku() {
        val y = Kayitlar.oku(k.yaz())
        assertEquals(k.yaz(), y.yaz())
        assertEquals(k.gunler, y.gunler); assertEquals(k.goz.keys, y.goz.keys); assertEquals(k.tamGun, y.tamGun); assertEquals(100L, y.zaman); assertEquals("m1", y.mesaj)
        assertEquals("", Kayitlar.oku("").yaz().removeSuffix("son=tamam\n")); assertTrue(Kayitlar.oku("bozuk\nxx=1").bos)
    }

    private fun p(an: String, bas: String, vararg s: String) = "paket=1\r\nan=${an}T10:00:00\r\nbas=$bas\r\nkalipta=0\r\nsn=5\r\nhedefdk=120\r\n" + s.joinToString("") { "$it\r\n" } + "son=tamam\r\n"

    @Test fun birlestirme() {
        val a = Kayitlar.BOS.birlestir(p("2026-12-10", "0001-01-01", "gun=2026-12-08|100|7200|0", "gun=2026-12-09|200|7200|0", "gun=2026-12-10|50|7200|0"), "a", 10)!!
        assertEquals(LocalDate.of(2026, 12, 10), a.tamGun)
        // iki gün sonra bugünü ve önceki kayıtlı günü getiren paket: arası dolu, ayın 10'u yenilendi
        val b = a.birlestir(p("2026-12-11", "2026-12-10", "gun=2026-12-10|7300|7200|0", "gun=2026-12-11|60|7200|0"), "b", 20)!!
        assertEquals(listOf(100, 200, 7300, 60), b.gunler.values.map { it.saniye }); assertEquals(LocalDate.of(2026, 12, 11), b.tamGun)
        // araya görülmemiş günler girdi: eksik olduğu bilinir, o günden sonrası istenir
        val c = b.birlestir(p("2026-12-18", "2026-12-17", "gun=2026-12-17|1|7200|0", "gun=2026-12-18|2|7200|0"), "c", 30)!!
        assertEquals(LocalDate.of(2026, 12, 11), c.tamGun); assertEquals(6, c.gunler.size)
        val e = c.birlestir(p("2026-12-18", "2026-12-11", "gun=2026-12-11|7201|7200|0", "gun=2026-12-15|9|7200|0", "gun=2026-12-17|1|7200|0", "gun=2026-12-18|3|7200|0"), "e", 40)!!
        assertEquals(LocalDate.of(2026, 12, 18), e.tamGun); assertEquals(listOf(100, 200, 7300, 7201, 9, 1, 3), e.gunler.values.map { it.saniye })
        // günü sıfırlayınca o gün kalkar
        assertEquals(0, e.birlestir(p("2026-12-18", "2026-12-17", "gun=2026-12-17|1|7200|0"), "f", 50)!!.saniye(LocalDate.of(2026, 12, 18)))
        // eski, yarım ya da başka bir şey
        assertSame(e, e.birlestir(p("2026-12-18", "2026-12-18"), "g", 39)); assertNull(e.birlestir("paket=1\nan=2026-12-18T10:00:00\nbas=2026-12-18\ngun=2026-12", "h", 60)); assertNull(e.birlestir("merhaba", "h", 60))
    }

    @Test fun sifre() {
        val a = Anahtar.oku("MODELIST1:AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8")!!
        assertEquals("deneme ş", a.ac(a.kapat("deneme ş")))
        val z = a.kapat("x"); z[25] = (z[25] + 1).toByte(); assertNull(a.ac(z)); assertNull(a.ac(ByteArray(3)))
        assertNull(Anahtar.oku("CIKTI1:AAEC")); assertNull(Anahtar.oku("MODELIST1:AAEC")); assertNull(Anahtar.oku(null))
    }
}
