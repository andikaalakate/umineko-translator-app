// Top-level build file. Versions pinned in gradle/libs.versions.toml.
// AGP 8.7.3 + Gradle 8.9 + Kotlin 2.0.21. Kotlin 2.0 Compose compiler is
// provided by org.jetbrains.kotlin.plugin.compose (libs.plugins.kotlin.compose).
plugins {
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.kotlin.android) apply false
    alias(libs.plugins.kotlin.serialization) apply false
    alias(libs.plugins.kotlin.compose) apply false
}

