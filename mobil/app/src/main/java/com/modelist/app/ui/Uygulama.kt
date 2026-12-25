package com.modelist.app.ui

import androidx.activity.compose.BackHandler
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.navigationBarsPadding
import androidx.compose.foundation.layout.statusBarsPadding
import androidx.compose.runtime.Composable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.saveable.rememberSaveable
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.lifecycle.compose.collectAsStateWithLifecycle
import com.modelist.app.AnaModel
import com.modelist.app.Yeni
import com.modelist.cekirdek.Donem
import com.modelist.cekirdek.Hat
import com.modelist.cekirdek.Kayitlar
import kotlinx.coroutines.delay
import java.time.LocalDate
import java.time.LocalDateTime

/** Karekod okuyucuyu açar, bitince gösterilecek hatayı (yoksa null) verir. */
typealias Tara = ((String?) -> Unit) -> Unit

@Composable
fun Uygulama(model: AnaModel, tara: Tara) {
    val k by model.kayitlar.collectAsStateWithLifecycle()
    val anahtar by model.anahtar.collectAsStateWithLifecycle()
    val hat by model.hat.collectAsStateWithLifecycle()
    val yeni by model.yeni.collectAsStateWithLifecycle()
    var ayar by rememberSaveable { mutableStateOf(false) }

    Box(Modifier.fillMaxSize().background(Renk.zemin).statusBarsPadding().navigationBarsPadding()) {
        when {
            k.bos && anahtar == null -> BaglanEkrani(tara)
            k.bos -> BekleEkrani(hat, tara, model::kaldir)
            ayar -> {
                BackHandler { ayar = false }
                AyarEkrani(k, if (anahtar == null) null else hat, yeni, { ayar = false }, tara, { ayar = false; model.kaldir() }, model::guncelle)
            }
            else -> Sekmeler(k, if (anahtar == null) null else hat, yeni, { ayar = true }, tara, model::guncelle, model::izinSec)
        }
    }
}

/** Günü izinli yapar ya da kaldırır; ikincisi Izin'deki durumlardan biri. */
typealias IzinSec = (LocalDate, Int) -> Unit

/** [hat] null: bilgisayara bağlı değil. */
@Composable
fun Sekmeler(k: Kayitlar, hat: Hat?, yeni: Yeni?, ayarAc: () -> Unit, tara: Tara, guncelle: () -> Unit, izinSec: IzinSec, ilk: Sekme = Sekme.Bugun, simdi: LocalDateTime? = null) {
    var sekme by rememberSaveable { mutableStateOf(ilk) }
    var donem by rememberSaveable { mutableStateOf(Donem.Gun) }
    var gun by remember { mutableStateOf<LocalDate?>(null) }        // raporda açılacak gün; null: son gün
    fun ac(d: Donem, g: LocalDate?) { donem = d; gun = g; sekme = Sekme.Rapor }

    val telefonGunu = (simdi ?: LocalDateTime.now()).toLocalDate()
    BackHandler(sekme != Sekme.Bugun) { sekme = Sekme.Bugun }
    Column(Modifier.fillMaxSize()) {
        Box(Modifier.weight(1f).fillMaxWidth()) {
            when (sekme) {
                Sekme.Bugun -> BugunEkrani(k, hat, simdi ?: saat(), yeni, ayarAc, tara, guncelle, izinSec, { ac(Donem.Gun, it) }, { ac(Donem.Hafta, null) })
                Sekme.Takvim -> TakvimEkrani(k, hat, telefonGunu, izinSec) { ac(Donem.Gun, it) }
                Sekme.Rapor -> RaporEkrani(k, donem, gun, { donem = it; gun = null }, { ac(Donem.Gun, it) }, telefonGunu = telefonGunu)
            }
        }
        AltCubuk(sekme) { if (it == Sekme.Rapor && sekme != Sekme.Rapor) { donem = Donem.Gun; gun = null }; sekme = it }
    }
}

/** Saniyede bir yenilenen saat. */
@Composable
fun saat(): LocalDateTime {
    var t by remember { mutableStateOf(LocalDateTime.now()) }
    LaunchedEffect(Unit) { while (true) { delay(1000L - System.currentTimeMillis() % 1000); t = LocalDateTime.now() } }
    return t
}
