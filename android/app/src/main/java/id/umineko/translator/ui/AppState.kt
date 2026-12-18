package id.umineko.translator.ui

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateMapOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.compose.runtime.snapshots.SnapshotStateMap
import id.umineko.translator.data.ChunkResult
import id.umineko.translator.data.GitHubClient
import id.umineko.translator.data.Packet
import id.umineko.translator.data.ProjectStore
import id.umineko.translator.data.TasksEntry
import id.umineko.translator.data.TokenStore
import id.umineko.translator.data.UtProject
import java.io.File
import kotlinx.serialization.encodeToString
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.launch
import kotlinx.coroutines.withContext

/** Holder passed through NavHost; holds single-session app state (no ViewModel boilerplate). */
class AppState(
    val tokenStore: TokenStore,
    val github: GitHubClient,
    val projectStore: ProjectStore,
) {
    var loggedIn by mutableStateOf(tokenStore.hasToken())
    var tasks by mutableStateOf<List<TasksEntry>>(emptyList())
    var loading by mutableStateOf(false)
    var message by mutableStateOf<String?>(null)

    // Current editing session
    var packet by mutableStateOf<Packet?>(null)
    var packetRelpath by mutableStateOf("")
    var results: SnapshotStateMap<Int, String> = mutableStateMapOf()
    var taskEntry by mutableStateOf<TasksEntry?>(null)

    val scope = CoroutineScope(SupervisorJob() + Dispatchers.Main)

    fun fail(msg: String) { message = msg }

    /** Run IO on Default, surface errors as readable message; loading flag for UI. */
    fun io(block: suspend () -> Unit) {
        loading = true
        scope.launch {
            try { withContext(Dispatchers.IO) { block() } }
            catch (e: Exception) { message = e.message ?: e.toString() }
            finally { loading = false }
        }
    }

    fun openPacket(relpath: String, task: TasksEntry?, onReady: () -> Unit) {
        io {
            val pkt = github.getPacket(relpath)
            // initial results: local draft (.utproj autosave) wins, else existing_idn
            val draft = projectStore.loadDraft(relpath)
            val init = mutableMapOf<Int, String>()
            for (item in pkt.items) {
                init[item.line] = draft?.results?.get(item.line)
                    ?: if (item.en.isEmpty()) "" else item.existingIdn
            }
            withContext(Dispatchers.Main) {
                packet = pkt; packetRelpath = relpath; taskEntry = task
                results.clear(); results.putAll(init)
                onReady()
            }
        }
    }

    fun autosave() {
        val p = packet ?: return
        projectStore.saveDraft(
            UtProject(version = 1, packetRelpath = packetRelpath,
                results = results.toMap(), savedAt = "")
        )
        @Suppress("UNUSED_EXPRESSION") p
    }

    fun resultJson(): String = chunkResultJson(ChunkResult.fromMap(results))

    fun draftPathFor(packetRelpathIn: String): String {
        // translation/packets/<ep>/<stem>_chunk_NNN.json ->
        // translation/draft/chunks/<ep>/<stem>_chunk_NNN.json
        val parts = packetRelpathIn.split("/")
        val ep = packet?.meta?.episode?.takeIf { it.isNotEmpty() }
            ?: (parts.getOrNull(2) ?: "")

        val name = parts.last()
        return "translation/draft/chunks/$ep/$name"
    }
}

fun chunkResultJson(r: ChunkResult): String =
    id.umineko.translator.data.PacketJson.encodeToString(r)

@Suppress("unused") private fun unused(f: File) = f.name
