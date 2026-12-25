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
 * birkaç kilobaytlık tek istekle alınır; bilgisayara bir şey sorulmaz, bildirim çıkmaz. Telefonda işaretlenen izin
 * iletilemeden uygulama kapanırsa onu da bu iş iletir.
 */
class SonBilgiIsi : JobService() {
    private var suren: Job? = null

    override fun onStartJob(p: JobParameters): Boolean {
        Depo.ac(this)
        val a = Depo.anahtar.value
        if (a == null || (p.jobId == SON_BILGI && Depo.ekranda)) return false
        suren = CoroutineScope(Dispatchers.IO).launch {
            runCatching { Depo.esitleyici(a).sonuncu() }        // bilgisayar izni bu arada öğrenmiş olabilir
            val iletildi = runCatching { Depo.izinYolla() }.isSuccess
            jobFinished(p, p.jobId == IZIN && !iletildi)
        }
        return true
    }

    override fun onStopJob(p: JobParameters): Boolean {
        suren?.cancel()
        return p.jobId == IZIN
    }

    companion object {
        private const val SON_BILGI = 1
        private const val IZIN = 2

        private fun is_(c: Context, no: Int) =
            JobInfo.Builder(no, ComponentName(c, SonBilgiIsi::class.java)).setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setPersisted(true)

        /** Bağlı bir bilgisayar varken durur, bağlantı kalkınca iptal edilir. */
        fun ayarla(c: Context, bagli: Boolean) {
            val s = c.getSystemService(JobScheduler::class.java)
            if (!bagli) { s.cancel(SON_BILGI); s.cancel(IZIN) }
            else if (s.getPendingJob(SON_BILGI) == null) s.schedule(is_(c, SON_BILGI).setPeriodic(4 * 3600_000L).build())
        }

        /** Az önce izin işaretlendi: yirmi saniye sonra, internet varsa, iletilip iletilmediğine bakılır; olmadıysa yeniden denenir. */
        fun izinIcin(c: Context) {
            c.getSystemService(JobScheduler::class.java)
                .schedule(is_(c, IZIN).setMinimumLatency(20_000).setBackoffCriteria(60_000, JobInfo.BACKOFF_POLICY_EXPONENTIAL).build())
        }
    }
}
