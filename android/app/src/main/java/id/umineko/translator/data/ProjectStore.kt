package id.umineko.translator.data

import android.content.Context
import java.io.File
import java.time.Instant
import kotlinx.serialization.encodeToString

/**
 * .utproj projects (TsukiRe .tsproj analogue) + local draft autosave in filesDir.
 * SAF export is handled by UI via CreateDocument writing [projectToJson].
 */
class ProjectStore(private val context: Context) {
    private fun draftFile(packetRelpath: String): File {
        val safe = packetRelpath.replace(Regex("""[^A-Za-z0-9._-]"""), "_")
        return File(context.filesDir, "drafts/$safe.utproj")
    }

    fun saveDraft(project: UtProject) {
        val withTime = project.copy(savedAt = Instant.now().toString())
        val f = draftFile(project.packetRelpath)
        f.parentFile?.mkdirs()
        f.writeText(projectToJson(withTime))
    }

    fun loadDraft(packetRelpath: String): UtProject? {
        val f = draftFile(packetRelpath)
        if (!f.exists()) return null
        return runCatching { PacketJson.decodeFromString<UtProject>(f.readText()) }.getOrNull()
    }

    fun projectToJson(p: UtProject): String = PacketJson.encodeToString(p)

    companion object {
        fun projectToJsonStatic(p: UtProject): String = PacketJson.encodeToString(p)
    }
}

fun chunkResultToJson(result: ChunkResult): String = PacketJson.encodeToString(result)
