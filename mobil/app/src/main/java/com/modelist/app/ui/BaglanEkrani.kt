package com.modelist.app.ui

import androidx.compose.foundation.Image
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.requiredSize
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.CircleShape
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
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.dp
import com.modelist.app.R
import com.modelist.cekirdek.Hat

/** Uygulamanın simgesi, köşeleri telefondaki gibi yuvarlak. */
@Composable
fun Logo(boy: Dp) = Box(Modifier.size(boy).clip(RoundedCornerShape(boy * 0.24f)), Alignment.Center) {
    // Uyarlanır simgenin görünen kısmı ortadaki üçte ikisidir
    Image(painterResource(R.drawable.ic_simge_arka), null, Modifier.requiredSize(boy * 1.5f))
    Image(painterResource(R.drawable.ic_simge_on), null, Modifier.requiredSize(boy * 1.5f))
}

/** İlk açılış: bilgisayardaki karekod okutulur. */
@Composable
fun BaglanEkrani(tara: Tara) {
    var hata by remember { mutableStateOf<String?>(null) }
    Column(Modifier.fillMaxSize().padding(horizontal = 28.dp, vertical = 24.dp)) {
        Column(Modifier.weight(1f).verticalScroll(rememberScrollState()), Arrangement.Center) {
            Logo(72.dp)
            Bosluk(24.dp)
            Yazi("Bilgisayardaki Modelist'i telefonunda gör", 28, kalin = true)
            Bosluk(28.dp)
            Adim(1, "Bilgisayarda Modelist'i aç, Ayarlar'dan Telefon'a gir.")
            Adim(2, "Orada çıkan karekodu buradan okut.")
            Bosluk(12.dp)
            Yazi("Kayıtların şifreli gelir, karekodu okutmayan göremez.", 15, renk = Renk.soluk)
        }
        hata?.let { Yazi(it, 15, Modifier.padding(bottom = 14.dp), renk = Renk.uyari) }
        Dugme("Karekodu tara") { hata = null; tara { hata = it } }
    }
}

@Composable
private fun Adim(no: Int, metin: String) = Row(Modifier.fillMaxWidth().padding(bottom = 14.dp)) {
    Box(Modifier.size(28.dp).background(Renk.acik, CircleShape), Alignment.Center) { Yazi("$no", 15, renk = Renk.ortaYazi, kalin = true, sabit = true) }
    Yazi(metin, 17, Modifier.padding(start = 14.dp, top = 2.dp))
}

/** Karekod okundu, ilk kayıtlar daha gelmedi. */
@Composable
fun BekleEkrani(hat: Hat, tara: Tara, vazgec: () -> Unit) {
    var hata by remember { mutableStateOf<String?>(null) }
    Column(Modifier.fillMaxSize().padding(28.dp), Arrangement.Center, Alignment.CenterHorizontally) {
        Logo(72.dp)
        Bosluk(24.dp)
        val (baslik, metin) = when (hat) {
            Hat.Baglaniyor, Hat.Canli -> "Kayıtlar geliyor" to "Bir iki saniye sürer."
            Hat.CevapYok -> "Bilgisayardan cevap yok" to "Bilgisayarda Modelist açık mı? Açılınca kayıtlar kendiliğinden gelir."
            Hat.InternetYok -> "Telefonda internet yok" to "İnternet gelince kayıtlar kendiliğinden gelir."
        }
        Yazi(baslik, 22, kalin = true, hiza = TextAlign.Center)
        Yazi(metin, 16, Modifier.padding(top = 6.dp), renk = Renk.soluk, hiza = TextAlign.Center)
        if (hat == Hat.CevapYok) {
            Bosluk(16.dp)
            Bag("Karekodu yeniden tara") { hata = null; tara { hata = it } }
            Bag("Vazgeç", renk = Renk.soluk, bas = vazgec)
        }
        hata?.let { Yazi(it, 15, Modifier.padding(top = 10.dp), renk = Renk.uyari, hiza = TextAlign.Center) }
    }
}
