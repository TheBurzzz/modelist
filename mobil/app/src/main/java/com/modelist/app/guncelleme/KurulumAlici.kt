package com.modelist.app.guncelleme

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.content.pm.PackageInstaller
import android.widget.Toast
import androidx.core.content.IntentCompat

/** Kurulumun sonucunu alır; onay gerekiyorsa Android'in kurulum ekranını açar. */
class KurulumAlici : BroadcastReceiver() {
    override fun onReceive(context: Context, intent: Intent) {
        when (intent.getIntExtra(PackageInstaller.EXTRA_STATUS, Int.MIN_VALUE)) {
            PackageInstaller.STATUS_PENDING_USER_ACTION -> {
                val onay = IntentCompat.getParcelableExtra(intent, Intent.EXTRA_INTENT, Intent::class.java) ?: return
                runCatching { context.startActivity(onay.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)) }
            }
            PackageInstaller.STATUS_SUCCESS, PackageInstaller.STATUS_FAILURE_ABORTED -> Unit
            else -> Toast.makeText(context, "Güncelleme kurulamadı. " + intent.getStringExtra(PackageInstaller.EXTRA_STATUS_MESSAGE).orEmpty(), Toast.LENGTH_LONG).show()
        }
    }

    companion object { const val EYLEM = "com.modelist.app.KURULUM" }
}
