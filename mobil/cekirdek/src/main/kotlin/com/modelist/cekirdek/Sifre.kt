package com.modelist.cekirdek

import java.io.ByteArrayInputStream
import java.io.ByteArrayOutputStream
import java.security.MessageDigest
import java.security.SecureRandom
import java.util.Base64
import java.util.zip.GZIPInputStream
import java.util.zip.GZIPOutputStream
import javax.crypto.Cipher
import javax.crypto.Mac
import javax.crypto.spec.IvParameterSpec
import javax.crypto.spec.SecretKeySpec

/**
 * Bilgisayarla paylaşılan gizli anahtar; karekodla geçer, başka hiçbir yere gitmez. Bilgisayardaki Sifre.cs ile birebir aynı olmalı.
 * Zarf: 1 | IV (16) | AES-256-CBC (gzip'li metin) | HMAC-SHA256 (öncesinin tümü).
 */
class Anahtar private constructor(gizli: ByteArray) {
    private val sifre = SecretKeySpec(turet(gizli, "modelist-sifre"), "AES")
    private val dogrulama = turet(gizli, "modelist-dogrulama")

    /** Bilgisayarın yazıp telefonun okuduğu yer. */
    val konu = "md-" + taban32(turet(gizli, "modelist-konu")).substring(0, 26)
    /** Telefonun yazıp bilgisayarın okuduğu yer. */
    val telefonKonusu = "$konu-t"
    /** Karekodun içindeki yazı. */
    val yazi = ONEK + Base64.getUrlEncoder().withoutPadding().encodeToString(gizli)

    private fun etiket(v: ByteArray, n: Int): ByteArray = Mac.getInstance("HmacSHA256").run { init(SecretKeySpec(dogrulama, "HmacSHA256")); update(v, 0, n); doFinal() }

    fun kapat(metin: String): ByteArray {
        val acik = ByteArrayOutputStream().also { o -> GZIPOutputStream(o).use { it.write(metin.toByteArray()) } }.toByteArray()
        val iv = ByteArray(16).also { SecureRandom().nextBytes(it) }
        val kapali = Cipher.getInstance("AES/CBC/PKCS5Padding").run { init(Cipher.ENCRYPT_MODE, sifre, IvParameterSpec(iv)); doFinal(acik) }
        val z = byteArrayOf(1) + iv + kapali
        return z + etiket(z, z.size)
    }

    /** Bu anahtarla kapatılmamışsa ya da bozulmuşsa null. */
    fun ac(zarf: ByteArray): String? {
        val n = zarf.size - 32
        if (n < 17 + 16 || zarf[0] != 1.toByte() || !MessageDigest.isEqual(etiket(zarf, n), zarf.copyOfRange(n, zarf.size))) return null
        return runCatching {
            val acik = Cipher.getInstance("AES/CBC/PKCS5Padding").run { init(Cipher.DECRYPT_MODE, sifre, IvParameterSpec(zarf, 1, 16)); doFinal(zarf, 17, n - 17) }
            GZIPInputStream(ByteArrayInputStream(acik)).use { it.readBytes().toString(Charsets.UTF_8) }
        }.getOrNull()
    }

    companion object {
        const val ONEK = "MODELIST1:"

        /** Yazı bizim karekodumuz değilse null. */
        fun oku(s: String?): Anahtar? {
            if (s == null || !s.startsWith(ONEK)) return null
            val g = runCatching { Base64.getUrlDecoder().decode(s.substring(ONEK.length).trim()) }.getOrNull()
            return if (g?.size == 32) Anahtar(g) else null
        }

        private fun turet(gizli: ByteArray, ad: String): ByteArray = Mac.getInstance("HmacSHA256").run { init(SecretKeySpec(gizli, "HmacSHA256")); doFinal(ad.toByteArray()) }

        private fun taban32(v: ByteArray) = buildString {
            var tampon = 0
            var bit = 0
            for (b in v) {
                tampon = (tampon shl 8 or (b.toInt() and 255)) and 0xFFFF
                bit += 8
                while (bit >= 5) { append("abcdefghijklmnopqrstuvwxyz234567"[tampon shr (bit - 5) and 31]); bit -= 5 }
            }
        }
    }
}
