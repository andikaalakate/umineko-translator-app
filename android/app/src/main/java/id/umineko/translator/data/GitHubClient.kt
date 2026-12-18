package id.umineko.translator.data

import android.util.Base64
import java.io.IOException
import java.util.concurrent.TimeUnit
import kotlinx.serialization.encodeToString
import kotlinx.serialization.json.JsonObject

import kotlinx.serialization.json.contentOrNull
import kotlinx.serialization.json.jsonObject
import kotlinx.serialization.json.jsonPrimitive
import okhttp3.FormBody
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody

/**
 * GitHub OAuth Device Flow + Contents API for repo umineko-idn-translation-work.
 * client_id comes from BuildConfig.GITHUB_CLIENT_ID (public identifier, "" allowed:
 * then device flow is disabled in UI and manual-token fallback is used).
 */
class GitHubClient(
    private val tokenStore: TokenStore,
    private val clientId: String,
) {
    private val http = OkHttpClient.Builder()
        .connectTimeout(15, TimeUnit.SECONDS)
        .readTimeout(30, TimeUnit.SECONDS)
        .build()

    val workRepo = "andikaalakate/umineko-idn-translation-work"

    data class DeviceCode(
        val deviceCode: String, val userCode: String, val verificationUri: String, val intervalSec: Int,
    )

    sealed interface PollResult {
        data class Success(val token: String) : PollResult
        data object Pending : PollResult
        data class SlowDown(val newIntervalSec: Int) : PollResult
        data class Failed(val message: String) : PollResult
    }

    /** Thrown for API errors; message is human-readable (incl. rate-limit). */
    class GitHubException(message: String) : IOException(message)

    private fun authReq(url: String, jsonBody: String? = null, acceptRaw: Boolean = false): Request {
        val b = Request.Builder().url(url)
            .header("Accept", if (acceptRaw) "application/vnd.github.raw+json" else "application/vnd.github+json")
            .header("X-GitHub-Api-Version", "2022-11-28")
        tokenStore.load()?.let { b.header("Authorization", "Bearer $it") }
        if (jsonBody != null) b.post(jsonBody.toRequestBody("application/json".toMediaType()))
        return b.build()
    }

    private fun executeText(req: Request): Pair<Int, String> {
        http.newCall(req).execute().use { resp ->
            val body = resp.body?.string() ?: ""
            if (resp.code == 403 && (resp.header("X-RateLimit-Remaining") == "0" || "rate limit" in body.lowercase())) {
                throw GitHubException("GitHub rate limit tercapai. Coba lagi nanti.")
            }
            if (resp.code !in 200..299) throw GitHubException("GitHub API ${resp.code}: ${body.take(300)}")
            return resp.code to body
        }
    }

    // ---------- Device flow ----------
    fun startDeviceFlow(): DeviceCode {
        require(clientId.isNotBlank()) { "client_id kosong (BuildConfig.GITHUB_CLIENT_ID belum diisi owner)" }
        val form = FormBody.Builder().add("client_id", clientId).add("scope", "repo").build()
        val req = Request.Builder().url("https://github.com/login/device/code")
            .header("Accept", "application/json").post(form).build()
        val (_, body) = executeText(req)
        val o = PacketJson.parseToJsonElement(body).jsonObject
        fun s(k: String) = o[k]?.jsonPrimitive?.contentOrNull ?: ""
        val err = s("error")
        if (err.isNotEmpty()) throw GitHubException("Device flow gagal: ${s("error_description").ifEmpty { err }}")
        return DeviceCode(
            deviceCode = s("device_code"), userCode = s("user_code"),
            verificationUri = s("verification_uri").ifEmpty { s("verification_url") },
            intervalSec = (o["interval"]?.jsonPrimitive?.contentOrNull?.toIntOrNull()) ?: 5,
        )
    }

    /** One poll attempt. Caller sleeps interval ( +5s on SlowDown ) and retries; Pending repeats. */
    fun pollDeviceFlow(deviceCode: String): PollResult {
        val form = FormBody.Builder()
            .add("client_id", clientId).add("device_code", deviceCode)
            .add("grant_type", "urn:ietf:params:oauth:grant-type:device_code").build()
        val req = Request.Builder().url("https://github.com/login/oauth/access_token")
            .header("Accept", "application/json").post(form).build()
        return try {
            val (_, body) = executeText(req)
            val o = PacketJson.parseToJsonElement(body).jsonObject
            fun s(k: String) = o[k]?.jsonPrimitive?.contentOrNull ?: ""
            when (val e = s("error")) {
                "" -> {
                    val tok = s("access_token")
                    if (tok.isNotEmpty()) { tokenStore.save(tok); PollResult.Success(tok) }
                    else PollResult.Failed("Respons token kosong.")
                }
                "authorization_pending" -> PollResult.Pending
                "slow_down" -> PollResult.SlowDown(
                    ((o["interval"]?.jsonPrimitive?.contentOrNull?.toIntOrNull()) ?: 5) + 5)
                "access_denied" -> PollResult.Failed("Akses ditolak pengguna.")
                "expired_token" -> PollResult.Failed("Kode kedaluwarsa. Mulai ulang login.")
                else -> PollResult.Failed(s("error_description").ifEmpty { e })
            }
        } catch (ex: GitHubException) { PollResult.Failed(ex.message ?: "poll gagal") }
    }

    // ---------- Contents API ----------
    private fun contentsUrl(path: String) =
        "https://api.github.com/repos/$workRepo/contents/${path.split("/").joinToString("/") { java.net.URLEncoder.encode(it, "UTF-8") }}"

    /** Raw file text via Accept: application/vnd.github.raw+json. */
    fun getRawFile(path: String): String = executeText(authReq(contentsUrl(path), acceptRaw = true)).second

    fun getPacket(path: String): Packet =
        PacketJson.decodeFromString<Packet>(getRawFile(path))

    fun getPacketIndex(path: String): PacketIndex =
        PacketJson.decodeFromString<PacketIndex>(getRawFile(path))

    fun getTasksYaml(): List<TasksEntry> = TasksYaml.parse(getRawFile("tasks.yaml"))

    /** SHA of existing file at path, or null if absent (404). */
    fun getFileSha(path: String): String? = try {
        val (_, body) = executeText(authReq(contentsUrl(path)))
        PacketJson.parseToJsonElement(body).jsonObject["sha"]?.jsonPrimitive?.contentOrNull
    } catch (e: GitHubException) {
        if (e.message?.contains("404") == true) null else throw e
    }

    /**
     * PUT file content. Includes sha on overwrite. Returns commit-ish response body.
     * Callers gate on validation; this client does not retry blindly (UI does 1 retry).
     */
    fun putFile(path: String, contentText: String, message: String, sha: String? = null): String {
        val b64 = Base64.encodeToString(contentText.toByteArray(Charsets.UTF_8), Base64.NO_WRAP)
        val payload = buildString {
            append("{\"message\":"); append(PacketJson.encodeToString(message))
            append(",\"content\":"); append(PacketJson.encodeToString(b64))
            append(",\"branch\":\"main\"")
            if (!sha.isNullOrEmpty()) { append(",\"sha\":"); append(PacketJson.encodeToString(sha)) }
            append("}")
        }
        val req = Request.Builder().url(contentsUrl(path))
            .header("Authorization", "Bearer ${tokenStore.load() ?: ""}")
            .header("Accept", "application/vnd.github+json")
            .header("X-GitHub-Api-Version", "2022-11-28")
            .put(payload.toRequestBody("application/json".toMediaType())).build()
        return executeText(req).second
    }

    /**
     * Push a chunk result with exactly ONE retry on IOException/5xx-class failures.
     * Rate-limit GitHubException (403 msg) is not retried.
     */
    fun pushChunkResult(path: String, resultJson: String, message: String) {
        var last: Exception? = null
        repeat(2) { attempt ->
            try {
                val sha = getFileSha(path)
                putFile(path, resultJson, message, sha)
                return
            } catch (e: GitHubException) {
                if (e.message?.contains("rate limit", ignoreCase = true) == true) throw e
                if (attempt == 1) throw e
                last = e
            } catch (e: IOException) {
                if (attempt == 1) throw e
                last = e
            }
        }
        throw last ?: IOException("push gagal")
    }

    @Suppress("unused") private fun unused(o: JsonObject) = o.size
}
