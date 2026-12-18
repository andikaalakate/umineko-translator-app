// Top-level build file. Versions pinned in gradle/libs.versions.toml.
// AGP 8.5.2 + Gradle 8.7 + Kotlin 1.9.24 (verified-compatible trio).
plugins {
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.kotlin.android) apply false
    alias(libs.plugins.kotlin.serialization) apply false
    // Compose compiler is driven by kotlin 1.9.24's built-in compose support
    // via buildFeatures.compose; no separate compose plugin needed <1.10.
}
