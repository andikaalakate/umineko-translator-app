package id.umineko.translator.ui

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.net.Uri
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.foundation.clickable
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.material3.Button
import androidx.compose.material3.Card
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.OutlinedTextField
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Text
import androidx.compose.material3.TextButton
import androidx.compose.material3.TopAppBar
import androidx.compose.runtime.Composable
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.rememberCoroutineScope
import androidx.compose.runtime.setValue
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import id.umineko.translator.BuildConfig
import id.umineko.translator.data.ChunkValidator
import id.umineko.translator.data.GitHubClient
import id.umineko.translator.data.PacketItem
import id.umineko.translator.data.PacketJson
import kotlinx.serialization.encodeToString
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch

// ---------------------------------------------------------------- Login
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun LoginScreen(state: AppState, onLoggedIn: () -> Unit) {
    val ctx = LocalContext.current
    var manualToken by remember { mutableStateOf("") }
    var device by remember { mutableStateOf<GitHubClient.DeviceCode?>(null) }
    var status by remember { mutableStateOf("") }
    val scope = rememberCoroutineScope()
    val clientId = BuildConfig.GITHUB_CLIENT_ID

    // SAF alternate path: open a single packet JSON for offline work.
    val openPacketLauncher = rememberLauncherForActivityResult(
        ActivityResultContracts.OpenDocument()
    ) { uri: Uri? ->
        if (uri != null) {
            state.io {
                val text = ctx.contentResolver.openInputStream(uri)?.bufferedReader()?.readText() ?: ""
                val pkt = PacketJson.decodeFromString<id.umineko.translator.data.Packet>(text)
                val rel = "local/${uri.lastPathSegment ?: "packet.json"}"
                val draft = state.projectStore.loadDraft(rel)
                val init = pkt.items.associate { it.line to (draft?.results?.get(it.line) ?: it.existingIdn) }
                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) {
                    state.packet = pkt; state.packetRelpath = rel
                    state.results.clear(); state.results.putAll(init)
                    state.taskEntry = null
                    onLoggedIn() // reuse navigation callback to editor via Review-less path handled by caller
                    state.message = "Packet lokal dimuat. Buka Editor dari Daftar setelah masuk, atau lanjut di sesi ini."
                }
            }
        }
    }

    Scaffold(topBar = { TopAppBar(title = { Text("Masuk — Umineko Translator") }) }) { pad ->
        Column(Modifier.fillMaxSize().padding(pad).padding(16.dp)) {
            if (state.message != null) Text(state.message!!, color = MaterialTheme.colorScheme.error)
            if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
            Spacer(Modifier.height(12.dp))

            Text("GitHub Device Flow", style = MaterialTheme.typography.titleMedium)
            if (clientId.isBlank()) {
                Text("client_id belum diisi owner (BuildConfig.GITHUB_CLIENT_ID kosong) — device flow nonaktif. Pakai token manual di bawah.")
            } else {
                OutlinedButton(onClick = {
                    scope.launch {
                        status = "Meminta kode perangkat…"
                        try {
                            val dc = kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.IO) {
                                state.github.startDeviceFlow()
                            }
                            device = dc; status = "Buka ${dc.verificationUri} lalu masukkan ${dc.userCode}"
                            var interval = dc.intervalSec
                            while (true) {
                                delay(interval * 1000L)
                                when (val r = kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.IO) {
                                    state.github.pollDeviceFlow(dc.deviceCode)
                                }) {
                                    is GitHubClient.PollResult.Success -> {
                                        state.loggedIn = true; status = "Berhasil masuk."; onLoggedIn(); break
                                    }
                                    GitHubClient.PollResult.Pending -> status = "Menunggu otorisasi…"
                                    is GitHubClient.PollResult.SlowDown -> { interval = r.newIntervalSec; status = "Pelankan polling (${interval}s)…" }
                                    is GitHubClient.PollResult.Failed -> { status = r.message; break }
                                }
                            }
                        } catch (e: Exception) { status = e.message ?: "gagal memulai device flow" }
                    }
                }, enabled = device == null) { Text("Masuk dengan GitHub") }
                device?.let { dc ->
                    Text("URL: ${dc.verificationUri}"); Text("Kode: ${dc.userCode}")
                    TextButton(onClick = {
                        val cm = ctx.getSystemService(Context.CLIPBOARD_SERVICE) as ClipboardManager
                        cm.setPrimaryClip(ClipData.newPlainText("kode", dc.userCode)); status = "Kode disalin."
                    }) { Text("Salin kode") }
                }
            }
            if (status.isNotEmpty()) Text(status)

            Spacer(Modifier.height(20.dp))
            Text("Token manual (fallback)", style = MaterialTheme.typography.titleMedium)
            Text("Fine-grained PAT dengan Contents: write pada work repo. Disimpan terenkripsi.")
            OutlinedTextField(manualToken, { manualToken = it }, label = { Text("Token GitHub") }, modifier = Modifier.fillMaxWidth())
            Button(onClick = {
                state.tokenStore.save(manualToken.trim()); state.loggedIn = true; onLoggedIn()
            }, enabled = manualToken.isNotBlank()) { Text("Simpan & masuk dengan token") }

            Spacer(Modifier.height(16.dp))
            OutlinedButton(onClick = { openPacketLauncher.launch(arrayOf("application/json", "text/plain")) }) {
                Text("Buka packet JSON lokal (SAF, offline)")
            }
        }
    }
}

// ---------------------------------------------------------------- Episodes / files
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun EpisodeListScreen(state: AppState, onEpisode: (String) -> Unit, onSettings: () -> Unit) {
    val episodes = remember(state.tasks) { state.tasks.groupBy { it.episode } }
    Scaffold(topBar = {
        TopAppBar(title = { Text("Episode") }, actions = { TextButton(onClick = onSettings) { Text("Pengaturan") } })
    }) { pad ->
        Column(Modifier.fillMaxSize().padding(pad)) {
            if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
            state.message?.let { Text(it, color = MaterialTheme.colorScheme.error, modifier = Modifier.padding(12.dp)) }
            if (state.tasks.isEmpty() && !state.loading) {
                Text("Belum ada data tugas. Masuk dulu lalu pull tasks.yaml.", Modifier.padding(16.dp))
                Button(onClick = { state.io { state.tasks = state.github.getTasksYaml() } }, Modifier.padding(16.dp)) {
                    Text("Muat tasks.yaml")
                }
            }
            LazyColumn {
                items(episodes.entries.sortedBy { it.key }.toList()) { (ep, entries) ->
                    val done = entries.count { it.status == "done" }
                    val proses = entries.count { it.status == "proses" }
                    val belum = entries.size - done - proses
                    Card(Modifier.fillMaxWidth().padding(8.dp).clickable { onEpisode(ep) }) {
                        Column(Modifier.padding(12.dp)) {
                            Text(ep, style = MaterialTheme.typography.titleMedium)
                            Text("done $done · proses $proses · belum $belum · total ${entries.size}")
                            if (entries.isNotEmpty()) {
                                LinearProgressIndicator(
                                    progress = { if (entries.isEmpty()) 0f else done.toFloat() / entries.size },
                                    modifier = Modifier.fillMaxWidth())
                            }
                        }
                    }
                }
            }
        }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun FileListScreen(state: AppState, episode: String, onBack: () -> Unit, onFile: (String, id.umineko.translator.data.TasksEntry?) -> Unit) {
    val files = remember(state.tasks, episode) { state.tasks.filter { it.episode == episode } }
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text("File $episode") },
                navigationIcon = { TextButton(onClick = onBack) { Text("‹") } },
            )
        },
    ) { pad ->
        LazyColumn(Modifier.fillMaxSize().padding(pad)) {
            items(files) { e ->
                Card(Modifier.fillMaxWidth().padding(8.dp).clickable { onFile(e.file, e) }) {
                    Column(Modifier.padding(12.dp)) {
                        Text(e.file); Text("${e.chapter} — ${e.status}" + if (e.translator.isNotEmpty()) " — ${e.translator}" else "")
                    }
                }
            }
        }
    }
}

// ---------------------------------------------------------------- Chunks
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun FileChunksScreen(
    state: AppState, episode: String, filePath: String, onBack: () -> Unit,
    onChunk: (relpath: String, task: id.umineko.translator.data.TasksEntry?) -> Unit,
) {
    var index by remember { mutableStateOf<id.umineko.translator.data.PacketIndex?>(null) }
    var err by remember { mutableStateOf<String?>(null) }
    val task = remember(state.tasks, filePath) { state.tasks.firstOrNull { it.file == filePath } }
    // file stem: story/ep1/idn/umi1_1.txt -> umi1_1 ; script packets live under packets/script/
    val stem = filePath.substringAfterLast("/").removeSuffix(".txt")
    val indexPath = if (episode == "script") "translation/packets/script/${stem}_index.json"
        else "translation/packets/$episode/${stem}_index.json"
    androidx.compose.runtime.LaunchedEffect(indexPath) {
        state.io {
            try {
                val idx = state.github.getPacketIndex(indexPath)
                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) { index = idx }
            } catch (e: Exception) {
                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) { err = e.message }
            }
        }
    }
    Scaffold(
        topBar = {
            TopAppBar(
                title = { Text(stem) },
                navigationIcon = { TextButton(onClick = onBack) { Text("‹") } },
            )
        },
    ) { pad ->

        Column(Modifier.fillMaxSize().padding(pad)) {
            if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
            err?.let { Text(it, color = MaterialTheme.colorScheme.error, modifier = Modifier.padding(12.dp)) }
            index?.let { idx ->
                Text("${idx.totalLines} baris · ${idx.chunks} chunk", Modifier.padding(12.dp))
                LazyColumn {
                    items(idx.packets) { pktPath ->
                        // packets[] may be absolute local paths from builder; reduce to repo-relative.
                        val rel = toRepoRelpath(pktPath, episode, stem)
                        val draft = state.projectStore.loadDraft(rel)
                        val label = rel.substringAfterLast("/")
                        Card(Modifier.fillMaxWidth().padding(8.dp).clickable { onChunk(rel, task) }) {
                            Column(Modifier.padding(12.dp)) {
                                Text(label)
                                Text(if (draft != null) "draft lokal: ${draft.results.size} baris tersimpan" else "belum ada draft lokal")
                            }
                        }
                    }
                }
            }
        }
    }
}

private fun toRepoRelpath(p: String, episode: String, stem: String): String {
    val marker = "translation/packets/"
    val at = p.indexOf(marker)
    if (at >= 0) return p.substring(at)
    val name = p.substringAfterLast("/").substringAfterLast("\\")
    return if (episode == "script") "translation/packets/script/$name"
    else "translation/packets/$episode/$name"
}

// ---------------------------------------------------------------- Editor
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun EditorScreen(state: AppState, onReview: () -> Unit, onBack: () -> Unit) {
    val packet = state.packet ?: run { Text("Tidak ada packet terbuka.", Modifier.padding(16.dp)); return }
    var showContext by remember { mutableStateOf(false) }
    val errorsByLine = remember(packet, state.results.toMap()) {
        ChunkValidator.validate(packet, state.results.toMap()).groupBy {
            Regex("""^L(\d+):""").find(it)?.groupValues?.get(1)?.toIntOrNull() ?: -1
        }
    }
    Scaffold(topBar = {
        TopAppBar(title = { Text("${packet.meta.episode} · chunk ${packet.meta.chunkIndex}/${packet.meta.totalChunks}") },
            navigationIcon = { TextButton(onClick = onBack) { Text("‹") } },
            actions = { TextButton(onClick = onReview) { Text("Review") } })
    }) { pad ->
        Column(Modifier.fillMaxSize().padding(pad)) {
            if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
            Row(Modifier.padding(8.dp)) {
                TextButton(onClick = { showContext = !showContext }) {
                    Text(if (showContext) "Sembunyikan konteks" else "Tampilkan prev/next konteks")
                }
                Text("Error: ${errorsByLine.values.sumOf { it.size }}", Modifier.padding(8.dp))
            }
            if (showContext) {
                Column(Modifier.padding(horizontal = 12.dp)) {
                    packet.meta.prevContext.forEach { Text("‹ L${it.line} ${it.speakerId}: ${it.en}") }
                    packet.meta.nextContext.forEach { Text("› L${it.line} ${it.speakerId}: ${it.en}") }
                }
            }
            if (packet.meta.matchedGlossary.isNotEmpty()) {
                Column(Modifier.padding(horizontal = 12.dp)) {
                    Text("Glosarium chunk ini:", style = MaterialTheme.typography.labelLarge)
                    packet.meta.matchedGlossary.forEach { g ->
                        Text("• ${g.source} → ${g.target}" + if (g.category.isNotEmpty()) " (${g.category})" else "")
                    }
                }
            }
            LazyColumn {
                items(packet.items, key = { it.line }) { item ->
                    EditorRow(state, packet.meta.speakersInChunk[item.speakerId]?.name ?: item.speakerName,
                        packet.meta.speakersInChunk[item.speakerId]?.voiceProfile ?: "", item,
                        errorsByLine[item.line] ?: emptyList())
                }
            }
        }
    }
}

@Composable
private fun EditorRow(state: AppState, displayName: String, voice: String, item: PacketItem, lineErrors: List<String>) {
    val value = state.results[item.line] ?: ""
    Card(Modifier.fillMaxWidth().padding(8.dp)) {
        Column(Modifier.padding(12.dp)) {
            Text("L${item.line} · $displayName · ${item.classification}" +
                if (voice.isNotEmpty()) " · voice: ${voice.take(80)}" else "")
            Text("EN: ${item.en}")
            if (item.jp.isNotBlank()) Text("JP: ${item.jp}")
            if (item.existingIdn.isNotBlank()) Text("existing_idn: ${item.existingIdn}")
            if (item.tmMatches.isNotEmpty()) {
                Text("TM (tap = pakai):", style = MaterialTheme.typography.labelMedium)
                item.tmMatches.forEach { tm ->
                    Text("• [${tm.confidence}] ${tm.translation}",
                        Modifier.clickable {
                            if (!item.isNonTranslatable) { state.results[item.line] = tm.translation; state.autosave() }
                        }.padding(vertical = 2.dp))
                }
            }
            if (item.isNonTranslatable) {
                Text(value.ifEmpty { "(read-only)" }, color = Color.Gray)
                Text("NON_TRANSLATABLE — read-only", color = Color.Gray)
            } else {
                OutlinedTextField(value, { state.results[item.line] = it; state.autosave() },
                    label = { Text("IDN (backtick luar wajib)") }, modifier = Modifier.fillMaxWidth())
            }
            lineErrors.forEach { Text(it, color = MaterialTheme.colorScheme.error) }
        }
    }
}

// ---------------------------------------------------------------- Review / export / push
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun ReviewScreen(state: AppState, onBack: () -> Unit) {
    val ctx = LocalContext.current
    val packet = state.packet ?: run { Text("Tidak ada packet.", Modifier.padding(16.dp)); return }
    var pushStatus by remember { mutableStateOf("") }
    var pushed by remember { mutableStateOf(false) }

    val createDoc = rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument("application/json")) { uri: Uri? ->
        if (uri != null) {
            state.io {
                ctx.contentResolver.openOutputStream(uri)?.use { it.write(state.resultJson().toByteArray()) }
                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) { pushStatus = "Export JSON selesai." }
            }
        }
    }
    val createProj = rememberLauncherForActivityResult(ActivityResultContracts.CreateDocument("application/json")) { uri: Uri? ->
        if (uri != null) {
            state.io {
                val proj = id.umineko.translator.data.UtProject(1, state.packetRelpath, state.results.toMap(), "")
                ctx.contentResolver.openOutputStream(uri)?.use {
                    it.write(id.umineko.translator.data.PacketJson.encodeToString(proj).toByteArray())
                }
                kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) { pushStatus = ".utproj tersimpan." }
            }
        }
    }

    Scaffold(topBar = {
        TopAppBar(title = { Text("Review & Export") },
            navigationIcon = { TextButton(onClick = onBack) { Text("‹") } })
    }) { pad ->
        Column(Modifier.fillMaxSize().padding(pad).padding(16.dp)) {
            if (state.loading) LinearProgressIndicator(Modifier.fillMaxWidth())
            val errors = ChunkValidator.validate(packet, state.results.toMap())
            Text("Chunk ${packet.meta.chunkIndex}/${packet.meta.totalChunks} · ${packet.items.size} item · ${errors.size} error")
            if (errors.isEmpty()) Text("Validasi lolos (0 error).", color = MaterialTheme.colorScheme.primary)
            LazyColumn(Modifier.weight(1f)) {
                items(errors) { Text(it, color = MaterialTheme.colorScheme.error) }
            }
            Button(onClick = { pushStatus = "Validasi: ${ChunkValidator.validate(packet, state.results.toMap()).size} error" }) { Text("Validasi ulang") }
            Spacer(Modifier.height(8.dp))
            OutlinedButton(onClick = { createDoc.launch("hasil_chunk_${packet.meta.chunkIndex}.json") }) { Text("Export hasil JSON (SAF)") }
            Spacer(Modifier.height(8.dp))
            OutlinedButton(onClick = { createProj.launch("proyek.utproj") }) { Text("Simpan .utproj (SAF)") }
            Spacer(Modifier.height(12.dp))
            // Push is hard-gated on zero validation errors. Do not bypass.
            Button(
                onClick = {
                    val stem = state.packetRelpath.substringAfterLast("/").removeSuffix(".json")
                    val translator = state.taskEntry?.translator?.takeIf { it.isNotBlank() } ?: "tim"
                    val ep = packet.meta.episode
                    val path = state.draftPathFor(state.packetRelpath)
                    val msg = "translate($ep/$stem chunk ${packet.meta.chunkIndex}): $translator"
                    pushStatus = "Mengirim ke $path …"
                    state.io {
                        state.github.pushChunkResult(path, state.resultJson(), msg)
                        kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.Main) {
                            pushed = true; pushStatus = "Push selesai: $path"
                        }
                    }
                },
                enabled = errors.isEmpty() && !state.loading,
            ) { Text(if (pushed) "Ter-push ✓" else "Push ke GitHub (draft)") }
            if (errors.isNotEmpty()) Text("Push nonaktif: perbaiki ${errors.size} error validasi dulu.")
            pushStatus.let { if (it.isNotEmpty()) Text(it) }
            state.message?.let { Text(it, color = MaterialTheme.colorScheme.error) }
        }
    }
}

// ---------------------------------------------------------------- Settings
@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun SettingsScreen(state: AppState, onBack: () -> Unit) {
    var token by remember { mutableStateOf("") }
    val cur = state.tokenStore.load()
    Scaffold(topBar = {
        TopAppBar(title = { Text("Pengaturan") }, navigationIcon = { TextButton(onClick = onBack) { Text("‹") } })
    }) { pad ->
        Column(Modifier.fillMaxSize().padding(pad).padding(16.dp)) {
            Text("client_id device flow: " + if (BuildConfig.GITHUB_CLIENT_ID.isBlank()) "(kosong — pakai token manual)" else "(terisi)")
            Text("Token tersimpan (terenkripsi): " + if (cur == null) "—" else "••••${cur.takeLast(4)}")
            OutlinedTextField(token, { token = it }, label = { Text("Token manual baru") }, modifier = Modifier.fillMaxWidth())
            Button(onClick = { state.tokenStore.save(token.trim()); state.loggedIn = true; token = "" }) { Text("Simpan token") }
            Spacer(Modifier.height(8.dp))
            OutlinedButton(onClick = { state.tokenStore.clear(); state.loggedIn = false; state.packet = null }) { Text("Keluar (hapus token)") }
            state.message?.let { Text(it, color = MaterialTheme.colorScheme.error) }
        }
    }
}
