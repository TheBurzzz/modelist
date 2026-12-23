package com.modelist.app.guncelleme

import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import android.os.Build
import com.modelist.app.BuildConfig
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONObject
import java.io.File
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import java.security.MessageDigest

class Surum(val ad: String, val apk: String, val boyut: Long, val sha256: String)

/** GitHub'daki mobil/guncelleme.json'a bakar; yeni sürümü indirir, doğrular, kurar. */
object Guncelleme {
    private fun baglan(adres: String) = (URL(BuildConfig.DEPO + adres).openConnection() as HttpURLConnection).apply {
        connectTimeout = 10_000
        readTimeout = 30_000
        setRequestProperty("Cache-Control", "no-cache")
        if (responseCode != HttpURLConnection.HTTP_OK) { disconnect(); throw IOException("HTTP $responseCode") }
    }

    suspend fun denetle(): Surum? = withContext(Dispatchers.IO) {
        val c = baglan("guncelleme.json?t=" + System.currentTimeMillis())
        val j = try { JSONObject(c.inputStream.use { it.readBytes().toString(Charsets.UTF_8) }) } finally { c.disconnect() }
        if (j.getInt("kod") <= BuildConfig.VERSION_CODE) null else Surum(j.getString("surum"), j.getString("apk"), j.getLong("boyut"), j.getString("sha256"))
    }

    suspend fun indir(context: Context, s: Surum, ilerleme: (Int) -> Unit): File = withContext(Dispatchers.IO) {
        val hedef = File(context.cacheDir, "Modelist.apk")
        val ozet = MessageDigest.getInstance("SHA-256")
        val c = baglan(s.apk)
        try {
            c.inputStream.use { g ->
                hedef.outputStream().use { o ->
                    val t = ByteArray(64 * 1024)
                    var gelen = 0L
                    while (true) {
                        val n = g.read(t)
                        if (n < 0) break
                        o.write(t, 0, n)
                        ozet.update(t, 0, n)
                        gelen += n
                        ilerleme((gelen * 100 / s.boyut).toInt().coerceIn(0, 100))
                    }
                }
            }
        } finally { c.disconnect() }
        if (ozet.digest().joinToString("") { "%02x".format(it) } != s.sha256) {
            hedef.delete()
            throw IOException("indirilen dosya doğrulanamadı")
        }
        hedef
    }

    /** Aynı anahtarla imzalanmamış dosyayı Android kendisi reddeder. */
    suspend fun kur(context: Context, apk: File) = withContext(Dispatchers.IO) {
        val y = context.packageManager.packageInstaller
        val p = PackageInstaller.SessionParams(PackageInstaller.SessionParams.MODE_FULL_INSTALL)
        p.setAppPackageName(context.packageName)
        if (Build.VERSION.SDK_INT >= 31) p.setRequireUserAction(PackageInstaller.SessionParams.USER_ACTION_NOT_REQUIRED)
        val no = y.createSession(p)
        y.openSession(no).use { s ->
            apk.inputStream().use { g -> s.openWrite("Modelist.apk", 0, apk.length()).use { o -> g.copyTo(o); s.fsync(o) } }
            val niyet = Intent(context, KurulumAlici::class.java).setAction(KurulumAlici.EYLEM)
            s.commit(PendingIntent.getBroadcast(context, no, niyet, PendingIntent.FLAG_UPDATE_CURRENT or (if (Build.VERSION.SDK_INT >= 31) PendingIntent.FLAG_MUTABLE else 0)).intentSender)
        }
    }
}
