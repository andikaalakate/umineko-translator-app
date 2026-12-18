package id.umineko.translator.data

import android.content.Context
import androidx.security.crypto.EncryptedSharedPreferences
import androidx.security.crypto.MasterKey

/** Token storage only via EncryptedSharedPreferences ("secure_tokens"). No plaintext prefs. */
class TokenStore(context: Context) {
    private val prefs = EncryptedSharedPreferences.create(
        context,
        "secure_tokens",
        MasterKey.Builder(context).setKeyScheme(MasterKey.KeyScheme.AES256_GCM).build(),
        EncryptedSharedPreferences.PrefKeyEncryptionScheme.AES256_SIV,
        EncryptedSharedPreferences.PrefValueEncryptionScheme.AES256_GCM,
    )

    fun save(token: String) = prefs.edit().putString(KEY, token).apply()
    fun load(): String? = prefs.getString(KEY, null)?.takeIf { it.isNotBlank() }
    fun clear() = prefs.edit().remove(KEY).apply()
    fun hasToken(): Boolean = !load().isNullOrEmpty()

    companion object { private const val KEY = "access_token" }
}
