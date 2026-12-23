package com.modelist.app

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.viewModels
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.lifecycleScope
import androidx.lifecycle.repeatOnLifecycle
import com.google.mlkit.vision.barcode.common.Barcode
import com.google.mlkit.vision.codescanner.GmsBarcodeScannerOptions
import com.google.mlkit.vision.codescanner.GmsBarcodeScanning
import com.modelist.app.ui.Tema
import com.modelist.app.ui.Uygulama
import kotlinx.coroutines.launch

class MainActivity : ComponentActivity() {
    private val model: AnaModel by viewModels()

    override fun onCreate(savedInstanceState: Bundle?) {
        enableEdgeToEdge()
        super.onCreate(savedInstanceState)
        lifecycleScope.launch {
            repeatOnLifecycle(Lifecycle.State.STARTED) {
                model.surumeBak()
                model.izle()
            }
        }
        setContent { Tema { Uygulama(model, ::tara) } }
    }

    /** Google'ın kod okuyucusu; kamera izni istemez. [sonuc]: gösterilecek hata, yoksa null. */
    private fun tara(sonuc: (String?) -> Unit) {
        val secenek = GmsBarcodeScannerOptions.Builder().setBarcodeFormats(Barcode.FORMAT_QR_CODE).enableAutoZoom().build()
        GmsBarcodeScanning.getClient(this, secenek).startScan()
            .addOnSuccessListener { sonuc(if (model.bagla(it.rawValue.orEmpty())) null else "Bu, Modelist'in karekodu değil. Bilgisayarda Modelist'in Telefon sayfasındakini okut.") }
            .addOnCanceledListener { sonuc(null) }
            .addOnFailureListener { sonuc("Kod okuyucu açılamadı. İnternetin açık olduğundan emin ol, biraz sonra yeniden dene.") }
    }
}
