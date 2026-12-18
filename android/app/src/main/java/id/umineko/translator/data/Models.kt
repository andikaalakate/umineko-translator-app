package id.umineko.translator.data

import kotlinx.serialization.SerialName
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json

/** Shared JSON config: packets use snake_case keys exactly as written by context_builder.py. */
val PacketJson: Json = Json {
    ignoreUnknownKeys = true
    isLenient = true
    encodeDefaults = true
}

@Serializable
data class Packet(
    val meta: PacketMeta = PacketMeta(),
    val items: List<PacketItem> = emptyList(),
)

@Serializable
data class PacketMeta(
    val episode: String = "",
    val file: String = "",
    @SerialName("chunk_index") val chunkIndex: Int = 0,
    @SerialName("total_chunks") val totalChunks: Int = 0,
    @SerialName("line_start") val lineStart: Int = 0,
    @SerialName("line_end") val lineEnd: Int = 0,
    @SerialName("entry_count") val entryCount: Int = 0,
    @SerialName("translatable_count") val translatableCount: Int = 0,
    @SerialName("prev_context") val prevContext: List<ContextLine> = emptyList(),
    @SerialName("next_context") val nextContext: List<ContextLine> = emptyList(),
    @SerialName("speakers_in_chunk") val speakersInChunk: Map<String, SpeakerInfo> = emptyMap(),
    @SerialName("matched_glossary") val matchedGlossary: List<GlossaryHit> = emptyList(),
)

@Serializable
data class ContextLine(
    val line: Int = 0,
    @SerialName("speaker_id") val speakerId: String = "",
    val en: String = "",
    val idn: String? = null,
)

@Serializable
data class SpeakerInfo(
    val name: String = "",
    val role: String = "",
    @SerialName("voice_profile") val voiceProfile: String = "",
)

@Serializable
data class GlossaryHit(
    val source: String = "",
    val target: String = "",
    val category: String = "",
    val status: String = "",
    val notes: String = "",
)

@Serializable
data class TmMatch(
    val translation: String = "",
    val speaker: String = "",
    val chapter: String = "",
    val confidence: Double = 0.0,
)

@Serializable
data class PacketItem(
    val line: Int = 0,
    @SerialName("game_line") val gameLine: Int? = null,
    @SerialName("game_cmd") val gameCmd: String = "",
    val label: String = "",
    @SerialName("scene_comment") val sceneComment: String = "",
    @SerialName("speaker_id") val speakerId: String = "",
    @SerialName("speaker_name") val speakerName: String = "",
    @SerialName("context_type") val contextType: String = "",
    val classification: String = "",
    val status: String = "",
    @SerialName("has_backticks") val hasBackticks: Boolean = true,
    @SerialName("lead_space_inside") val leadSpaceInside: Boolean = false,
    @SerialName("entry_brace_depth") val entryBraceDepth: Int = 0,
    val en: String = "",
    @SerialName("en_clean") val enClean: String = "",
    val jp: String = "",
    @SerialName("existing_idn") val existingIdn: String = "",
    @SerialName("tags_required") val tagsRequired: List<String> = emptyList(),
    @SerialName("jp_inline_spans") val jpInlineSpans: List<String> = emptyList(),
    @SerialName("brackets_required") val bracketsRequired: List<String> = emptyList(),
    @SerialName("translator_notes") val translatorNotes: List<String> = emptyList(),
    @SerialName("tm_matches") val tmMatches: List<TmMatch> = emptyList(),
) {
    val isNonTranslatable: Boolean get() = classification == "NON_TRANSLATABLE"
}

/** Translator output file: {"items":[{"line":<int>,"idn":<str>}]} */
@Serializable
data class ChunkResultItem(
    val line: Int,
    val idn: String,
)

@Serializable
data class ChunkResult(
    val items: List<ChunkResultItem> = emptyList(),
) {
    fun toMap(): Map<Int, String> = items.associate { it.line to it.idn }
    companion object {
        fun fromMap(map: Map<Int, String>): ChunkResult =
            ChunkResult(items = map.entries.sortedBy { it.key }.map { ChunkResultItem(it.key, it.value) })
    }
}

/** <stem>_index.json written by context_builder: {episode,file,total_lines,chunks,packets[]} */
@Serializable
data class PacketIndex(
    val episode: String = "",
    val file: String = "",
    @SerialName("total_lines") val totalLines: Int = 0,
    val chunks: Int = 0,
    val packets: List<String> = emptyList(),
)

/** One tasks.yaml entry (subset parser in TasksYaml.kt). */
data class TasksEntry(
    val episode: String = "",
    val file: String = "",
    val chapter: String = "",
    val status: String = "belum",
    val translator: String = "",
    val updatedAt: String = "",
)

/** .utproj project file (TsukiRe .tsproj analogue). */
@Serializable
data class UtProject(
    val version: Int = 1,
    @SerialName("packet_relpath") val packetRelpath: String = "",
    val results: Map<Int, String> = emptyMap(),
    @SerialName("saved_at") val savedAt: String = "",
)
