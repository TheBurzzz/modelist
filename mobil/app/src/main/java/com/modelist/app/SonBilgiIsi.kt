package com.modelist.app

import android.app.job.JobInfo
import android.app.job.JobParameters
import android.app.job.JobScheduler
import android.app.job.JobService
import android.content.ComponentName
import android.content.Context
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.Job
import kotlinx.coroutines.launch

/**
 * Bilgisayarın son gönderdiği aradaki sunucuda yarım gün durur. Uygulama açılmasa da kaybolmasın diye dört saatte bir,
 * birkaç kilobaytlık tek istekle alınır; bilgisayara bir şey sorulmaz, bildirim çıkmaz.
 */
class SonBilgiIsi : JobService() {
    private var suren: Job? = null

    override fun onStartJob(p: JobParameters): Boolean {
        Depo.ac(this)
        val a = Depo.anahtar.value
        if (a == null || Depo.ekranda) return false
        suren = CoroutineScope(Dispatchers.IO).launch {
            runCatching { Depo.esitleyici(a).sonuncu() }
            jobFinished(p, false)
        }
        return true
    }

    override fun onStopJob(p: JobParameters): Boolean {
        suren?.cancel()
        return false
    }

    companion object {
        private const val NO = 1

        /** Bağlı bir bilgisayar varken durur, bağlantı kalkınca iptal edilir. */
        fun ayarla(c: Context, bagli: Boolean) {
            val s = c.getSystemService(JobScheduler::class.java)
            if (!bagli) s.cancel(NO)
            else if (s.getPendingJob(NO) == null)
                s.schedule(
                    JobInfo.Builder(NO, ComponentName(c, SonBilgiIsi::class.java))
                        .setPeriodic(4 * 3600_000L).setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setPersisted(true).build(),
                )
        }
    }
}
