import org.jetbrains.kotlin.gradle.dsl.JvmTarget

// Android'e bağlı olmayan kısım: kayıtlar, hesaplar, şifreleme, bilgisayarla konuşma.
plugins {
    id("org.jetbrains.kotlin.jvm")
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

kotlin {
    compilerOptions { jvmTarget.set(JvmTarget.JVM_17) }
}

dependencies {
    implementation("org.jetbrains.kotlinx:kotlinx-coroutines-core:1.9.0")
    compileOnly("org.json:json:20240303")       // telefonda Android'in kendisinde var
    testImplementation("org.json:json:20240303")
    testImplementation("junit:junit:4.13.2")
}

tasks.test {
    // Bilgisayarla gerçekten konuşan deneme yalnız istenince çalışır
    systemProperty("canli", System.getenv("MODELIST_CANLI") ?: "")
    outputs.upToDateWhen { false }
    testLogging { events("failed", "standardOut"); exceptionFormat = org.gradle.api.tasks.testing.logging.TestExceptionFormat.FULL }
}
