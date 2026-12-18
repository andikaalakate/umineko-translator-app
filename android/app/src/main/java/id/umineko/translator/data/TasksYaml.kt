package id.umineko.translator.data

/**
 * Minimal parser for the exact shape gen_tasks.py writes: a top-level list of
 * maps with keys episode/file/chapter/status/translator/updated_at, values
 * plain or single-quoted. No external YAML lib for this fixed subset.
 */
object TasksYaml {
    fun parse(text: String): List<TasksEntry> {
        val out = mutableListOf<TasksEntry>()
        var cur = mutableMapOf<String, String>()
        fun flush() {
            if (cur.isNotEmpty()) {
                out.add(
                    TasksEntry(
                        episode = cur["episode"] ?: "",
                        file = cur["file"] ?: "",
                        chapter = cur["chapter"] ?: "",
                        status = cur["status"] ?: "belum",
                        translator = cur["translator"] ?: "",
                        updatedAt = cur["updated_at"] ?: "",
                    )
                )
                cur = mutableMapOf()
            }
        }
        for (raw in text.lineSequence()) {
            val line = raw.trimEnd()
            if (line.isBlank() || line.trimStart().startsWith("#")) continue
            val trimmed = line.trimStart()
            if (trimmed.startsWith("- episode:") || trimmed.startsWith("-episode:")) {
                flush()
                cur["episode"] = unquote(trimmed.substringAfter("episode:").trim())
                continue
            }
            val m = Regex("""^([A-Za-z_]+):\s*(.*)$""").matchEntire(trimmed) ?: continue
            val key = m.groupValues[1]
            if (key in setOf("episode", "file", "chapter", "status", "translator", "updated_at")) {
                cur[key] = unquote(m.groupValues[2].trim())
            }
        }
        flush()
        return out
    }

    private fun unquote(v: String): String = when {
        v.length >= 2 && v.startsWith("'") && v.endsWith("'") -> v.substring(1, v.length - 1).replace("''", "'")
        v.length >= 2 && v.startsWith("\"") && v.endsWith("\"") -> v.substring(1, v.length - 1)
        else -> v
    }
}
