import java.util.Properties

plugins {
    id("com.android.application")
    id("org.jetbrains.kotlin.android")
    id("org.jetbrains.kotlin.plugin.compose")
}

// İmza bilgileri depoya girmez: yayinla.sh, imza.properties'i gizli anahtar deposundan üretir.
val imza = Properties().apply {
    val dosya = rootProject.file("imza.properties")
    if (dosya.exists()) dosya.inputStream().use { load(it) }
}

android {
    namespace = "com.modelist.app"
    compileSdk = 35
    buildToolsVersion = "35.0.0"

    defaultConfig {
        applicationId = "com.modelist.app"
        minSdk = 29
        targetSdk = 35
        versionCode = 1
        versionName = "3.4.0"       // bilgisayardaki Modelist ile hep aynı
        buildConfigField("String", "NTFY", "\"https://ntfy.sh\"")
        buildConfigField("String", "DEPO", "\"https://raw.githubusercontent.com/TheBurzzz/modelist/main/mobil/\"")
    }

    signingConfigs {
        create("yayin") {
            if (imza.getProperty("storeFile") != null) {
                storeFile = file(imza.getProperty("storeFile"))
                storePassword = imza.getProperty("storePassword")
                keyAlias = imza.getProperty("keyAlias")
                keyPassword = imza.getProperty("keyPassword")
            }
        }
    }

    buildTypes {
        release {
            isMinifyEnabled = true
            isShrinkResources = true
            proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"))
            if (imza.getProperty("storeFile") != null) signingConfig = signingConfigs.getByName("yayin")
        }
        debug {
            // Öykünücüde deneme: ntfy.sh ve GitHub yerine bilgisayardaki taklitleri
            buildConfigField("String", "NTFY", "\"${System.getenv("MODELIST_NTFY") ?: "https://ntfy.sh"}\"")
            buildConfigField("String", "DEPO", "\"${System.getenv("MODELIST_DEPO") ?: "https://raw.githubusercontent.com/TheBurzzz/modelist/main/mobil/"}\"")
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
    kotlinOptions { jvmTarget = "17" }
    buildFeatures {
        compose = true
        buildConfig = true
    }
    packaging { resources.excludes += listOf("/META-INF/{AL2.0,LGPL2.1}", "/META-INF/*.version", "/kotlin/**", "DebugProbesKt.bin", "kotlin-tooling-metadata.json") }
    testOptions.unitTests {
        isIncludeAndroidResources = true
        all {
            it.systemProperty("ekranlar", System.getenv("MODELIST_EKRANLAR") ?: "")
            it.systemProperty("robolectric.dependency.repo.url", "https://maven-central.storage-download.googleapis.com/maven2")
            it.systemProperty("robolectric.graphicsMode", "NATIVE")
            it.maxHeapSize = "2g"
        }
    }
}

dependencies {
    implementation(project(":cekirdek"))
    implementation(platform("androidx.compose:compose-bom:2024.12.01"))
    implementation("androidx.core:core-ktx:1.15.0")
    implementation("androidx.activity:activity-compose:1.9.3")
    implementation("androidx.lifecycle:lifecycle-viewmodel-compose:2.8.7")
    implementation("androidx.lifecycle:lifecycle-runtime-compose:2.8.7")
    implementation("androidx.compose.foundation:foundation")
    implementation("androidx.compose.material3:material3")
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-android:1.9.0")
    // Karekod okuma: Google'ın kod okuyucusu, kamera izni gerekmez
    implementation("com.google.android.gms:play-services-code-scanner:16.1.0")

    // Ekranları telefonsuz çizip resme alan deneme (EkranTest)
    testImplementation("junit:junit:4.13.2")
    testImplementation("org.robolectric:robolectric:4.14.1")
    testImplementation(platform("androidx.compose:compose-bom:2024.12.01"))
    testImplementation("androidx.compose.ui:ui-test-junit4")
    debugImplementation("androidx.compose.ui:ui-test-manifest")
}
