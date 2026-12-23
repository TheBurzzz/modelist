package com.modelist.app.ui

import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.heightIn
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import com.modelist.app.BuildConfig
import com.modelist.app.Yeni
import com.modelist.cekirdek.Hat
import com.modelist.cekirdek.Kayitlar
import com.modelist.cekirdek.Tarih
import java.time.LocalDateTime

@Composable
fun AyarEkrani(k: Kayitlar, hat: Hat?, yeni: Yeni?, geri: () -> Unit, tara: Tara, kaldir: () -> Unit, guncelle: () -> Unit, simdi: LocalDateTime = LocalDateTime.now()) {
    var sor by remember { mutableStateOf(false) }
    var hata by remember { mutableStateOf<String?>(null) }
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).padding(horizontal = Kenar)) {
        Row(Modifier.fillMaxWidth().padding(top = 8.dp), Arrangement.Start, Alignment.CenterVertically) {
            SimgeDugme("Geri", geri, Modifier.padding(end = 4.dp)) { ok(it, false) }
            Yazi("Ayarlar", 20, kalin = true)
        }
        Bosluk(10.dp)
        Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(16.dp)).background(Renk.kart).border(1.dp, Renk.kenar, RoundedCornerShape(16.dp))) {
            Satir("Bilgisayar", when (hat) { Hat.Canli -> "bağlı"; Hat.Baglaniyor -> "soruluyor"; Hat.CevapYok -> "cevap yok"; Hat.InternetYok -> "internet yok"; null -> "bağlı değil" })
            Cizgi()
            Satir("Son bilgi", Tarih.ne(k.an!!, simdi))
            Cizgi()
            if (hat != null) {
                if (!sor) Satir("Bağlantıyı kaldır", "", bas = { sor = true })
                else Column(Modifier.padding(start = 16.dp, end = 8.dp, top = 12.dp)) {
                    Yazi("Telefondaki kayıtlar silinir, bilgisayardakiler durur.", 15)
                    Row(Modifier.fillMaxWidth(), Arrangement.End) {
                        Bag("Kalsın", renk = Renk.soluk) { sor = false }
                        Bag("Kaldır", renk = Renk.uyari, bas = kaldir)
                    }
                }
            } else Satir("Karekodu tara", "", bas = { hata = null; tara { hata = it } })
        }
        hata?.let { Yazi(it, 15, Modifier.padding(top = 10.dp), renk = Renk.uyari) }
        Yazi("Bilgisayardaki Modelist kayıtları şifreleyip yollar. Bilgisayar kapalıyken en son yolladıkları görünür.", 14, Modifier.padding(horizontal = 4.dp, vertical = 14.dp), renk = Renk.soluk)
        if (yeni != null) YeniSurum(yeni, guncelle)

        Column(Modifier.fillMaxWidth().padding(top = 28.dp, bottom = 24.dp), horizontalAlignment = Alignment.CenterHorizontally) {
            Logo(44.dp)
            Yazi("Modelist ${BuildConfig.VERSION_NAME}", 16, Modifier.padding(top = 10.dp), kalin = true)
            Yazi("Created by Şamil Yeşil", 13, renk = Renk.soluk, hiza = TextAlign.Center)
        }
    }
}

@Composable
private fun Satir(ad: String, deger: String, bas: (() -> Unit)? = null) = Row(
    Modifier.fillMaxWidth().then(if (bas == null) Modifier else Modifier.clickable(role = Role.Button, onClick = bas)).heightIn(min = 54.dp).padding(horizontal = 16.dp),
    verticalAlignment = Alignment.CenterVertically,
) {
    Yazi(ad, 16, renk = if (bas != null) Renk.vurgu else Renk.murekkep, kalin = bas != null, satir = 1)
    Spacer(Modifier.weight(1f))
    Yazi(deger, 15, renk = Renk.soluk, satir = 1)
}

@Composable private fun Cizgi() = Box(Modifier.fillMaxWidth().padding(horizontal = 16.dp).height(1.dp).background(Renk.kenar))
