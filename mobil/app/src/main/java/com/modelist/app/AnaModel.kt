package com.modelist.app

import android.app.Application
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import com.modelist.app.guncelleme.Guncelleme
import com.modelist.app.guncelleme.Surum
import com.modelist.cekirdek.Anahtar
import com.modelist.cekirdek.Hat
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.ExperimentalCoroutinesApi
import kotlinx.coroutines.Job
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.collectLatest
import kotlinx.coroutines.launch
import java.io.IOException
import java.time.LocalDate

/** Yeni sürümün hâli; [yuzde] indirilirken, [hata] olmadıysa neden. */
data class Yeni(val surum: Surum, val yuzde: Int? = null, val hata: String? = null)

class AnaModel(private val app: Application) : AndroidViewModel(app) {
    init { Depo.ac(app) }

    val kayitlar = Depo.kayitlar
    val anahtar = Depo.anahtar
    private val _hat = MutableStateFlow(Hat.Baglaniyor)
    val hat: StateFlow<Hat> = _hat

    /** Ekran açıkken bilgisayarı dinler. */
    suspend fun izle() {
        Depo.ekranda = true
        try {
            anahtar.collectLatest { a ->
                SonBilgiIsi.ayarla(app, a != null)
                if (a == null) return@collectLatest
                val e = Depo.esitleyici(a)
                coroutineScope {
                    launch { e.hat.collect { _hat.value = it } }
                    e.izle()
                }
            }
        } finally { Depo.ekranda = false }
    }

    /** Okunan yazı Modelist'in karekodu değilse false. */
    fun bagla(yazi: String): Boolean {
        val a = Anahtar.oku(yazi) ?: return false
        _hat.value = Hat.Baglaniyor
        Depo.bagla(a)
        return true
    }

    fun kaldir() {
        val a = anahtar.value
        // Ekran kapansa da haber gitsin ki bilgisayar göndermeyi bıraksın
        if (a != null) CoroutineScope(Dispatchers.IO).launch { runCatching { Depo.esitleyici(a).kaldir() } }
        Depo.sil()
    }

    // ---------------------------------------------------------------- izin
    @OptIn(ExperimentalCoroutinesApi::class)
    private val sirali = CoroutineScope(SupervisorJob() + Dispatchers.IO.limitedParallelism(1))
    private var iletim: Job? = null

    /** Takvimden ya da Bugün'den. Ekranda hemen görünür; art arda basılırken beklenir, sonra bilgisayara iletilir. */
    fun izinSec(gun: LocalDate, durum: Int) {
        sirali.launch {
            Depo.izinle(gun, durum)
            SonBilgiIsi.izinIcin(app)       // uygulama kapansa, internet olmasa da iletilsin
        }
        iletim?.cancel()
        iletim = CoroutineScope(Dispatchers.IO).launch {
            delay(800)
            runCatching { Depo.izinYolla() }
        }
    }

    // ---------------------------------------------------------------- güncelleme
    private val _yeni = MutableStateFlow<Yeni?>(null)
    val yeni: StateFlow<Yeni?> = _yeni
    private var bakildi = 0L

    /** Uygulama her açılışta, en çok saatte bir bakar. */
    fun surumeBak() {
        val simdi = System.currentTimeMillis()
        if (simdi - bakildi in 0..3600_000L) return
        bakildi = simdi
        viewModelScope.launch {
            try { Guncelleme.denetle()?.let { if (_yeni.value?.yuzde == null) _yeni.value = Yeni(it) } } catch (e: Exception) { bakildi = 0 }
        }
    }

    fun guncelle() {
        val s = _yeni.value?.surum ?: return
        if (_yeni.value?.yuzde != null) return
        _yeni.value = Yeni(s, 0)
        viewModelScope.launch {
            _yeni.value = try {
                val apk = Guncelleme.indir(app, s) { _yeni.value = Yeni(s, it) }
                Guncelleme.kur(app, apk)
                Yeni(s)
            } catch (e: IOException) { Yeni(s, hata = "İndirilemedi, yeniden dene.") }
        }
    }
}
