package id.umineko.translator.data

/**
 * Local port of pipeline/check_chunk.py:validate_chunk + helpers in
 * pipeline/common.py (unwrap_backticks, strip_translator_notes, strip_all_tags,
 * extract_tag_signatures, extract_jp_inline_spans, extract_bracket_tokens)
 * + BANNED_TERM_RULES from pipeline/qa_scanner.py, filtered to HIGH/MEDIUM.
 *
 * Error strings mirror the Python messages verbatim: "L<n>: ...".
 * Rule order follows Python exactly.
 */
object ChunkValidator {

    // ---- qa_scanner.BANNED_TERM_RULES (HIGH/MEDIUM only; LOW ignored, as in check_chunk) ----
    private data class Banned(val label: String, val regex: Regex, val severity: String, val advice: String)

    private val BANNED: List<Banned> = listOf(
        Banned("Taman Emas", Regex("""\btaman emas\b""", RegexOption.IGNORE_CASE), "HIGH",
            "Gunakan 'Tanah Emas' untuk Golden Land."),
        Banned("Negeri Emas", Regex("""\bnegeri emas\b""", RegexOption.IGNORE_CASE), "HIGH",
            "Gunakan 'Tanah Emas' untuk Golden Land."),
        Banned("Dunia Emas", Regex("""\bdunia emas\b""", RegexOption.IGNORE_CASE), "HIGH",
            "Gunakan 'Tanah Emas' untuk Golden Land."),
        Banned("Perabot", Regex("""\bperabot(?:an)?\b""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Untuk istilah sihir gunakan 'furnitur', bukan 'perabot'."),
        Banned("Penyihir Tak Terbatas", Regex("""\bpenyihir tak terbatas\b""", RegexOption.IGNORE_CASE), "HIGH",
            "Gunakan 'Penyihir Tanpa Akhir'."),
        Banned("Sihir Tak Terbatas", Regex("""\bsihir tak terbatas\b""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Konsistenkan dengan Tanpa Akhir: 'Sihir Tanpa Akhir'."),
        Banned("Penyihir Tak Berujung", Regex("""\bpenyihir tak berujung\b""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Gunakan 'Penyihir Tanpa Akhir'."),
        Banned("Penyihir Abadi", Regex("""\bpenyihir abadi\b""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Gunakan 'Penyihir Tanpa Akhir'."),
        Banned("Truth IDN lama (gunakan Red/Blue/Gold Truth)",
            Regex("""\b[Kk]ebenaran (?:[Mm]erah|[Bb]iru|[Ee]mas|[Kk]eemasan)\b"""), "HIGH",
            "Kebijakan retensi Inggris: gunakan Red Truth / Blue Truth / Gold(en) Truth."),
        Banned("Tombak Api Penyucian", Regex("""\btombak api penyucian\b""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Standar kanon Chiru: 'Tujuh Pasak Api Penyucian'."),
        Banned("Sakutaro tanpa u", Regex("""\bsakutaro\b(?!u)""", RegexOption.IGNORE_CASE), "MEDIUM",
            "Standar menu.txt Chiru: 'Sakutarou'."),
        // LOW rules ("tidak ada gunanya", MTL phrasing) omitted: check_chunk ignores LOW.
        Banned("Lowercase 'anda'", Regex("""\banda\b"""), "MEDIUM",
            "Sapaan formal 'Anda' wajib diawali huruf kapital."),
        Banned("Spasi sebelum tanda baca", Regex("""(?<!\.) [?!,;:]"""), "MEDIUM",
            "Hapus spasi berlebih sebelum tanda baca."),
    )

    private val PARAM_TAGS = setOf("p", "e", "f", "c", "a", "m", "o", "g", "y", "n", "loghint")
    private val NOTE_TAGS = setOf("NOTE", "Comment", "FIXME")
    private val LEAKS = listOf("{NOTE:", "{Comment:", "{FIXME", "{rubi:")

    /** common.unwrap_backticks -> (hasBackticks, inner, leadSpace, trailSpace) */
    data class Unwrapped(val hasBackticks: Boolean, val inner: String, val leadSpace: Boolean, val trailSpace: Boolean)

    fun unwrapBackticks(raw: String): Unwrapped {
        if (raw.isEmpty()) return Unwrapped(false, "", false, false)
        val stripped = raw.trimEnd('\r', '\n')
        return if (stripped.length >= 2 && stripped.startsWith("`") && stripped.endsWith("`")) {
            val inner = stripped.substring(1, stripped.length - 1)
            Unwrapped(true, inner, inner.startsWith(" "), inner.endsWith(" "))
        } else {
            Unwrapped(false, stripped, stripped.startsWith(" "), stripped.endsWith(" "))
        }
    }

    /** common.strip_translator_notes: remove balanced {NOTE:...}/{Comment:...}/{FIXME...} spans. */
    fun stripTranslatorNotes(text: String): Pair<String, List<String>> {
        val extracted = mutableListOf<String>()
        val out = StringBuilder()
        var i = 0
        val n = text.length
        while (i < n) {
            if (text[i] == '{') {
                var depth = 0
                var j = i
                while (j < n) {
                    if (text[j] == '{') depth++
                    else if (text[j] == '}') {
                        depth--
                        if (depth == 0) break
                    }
                    j++
                }
                if (j < n && depth == 0) {
                    val body = text.substring(i + 1, j)
                    val tagName = body.substringBefore(":").trimEnd('?')
                    if (tagName in NOTE_TAGS || body.startsWith("FIXME")) {
                        extracted.add(text.substring(i, j + 1))
                        i = j + 1
                        continue
                    }
                }
            }
            out.append(text[i]); i++
        }
        return out.toString() to extracted
    }

    /**
     * common.strip_all_tags: notes removed; {ruby:BASE:furigana}->BASE;
     * {p|e|f|c|a|m|o|g|y|n|loghint:param:DISPLAY}->DISPLAY; {i|nobr|nobreak:X}->X;
     * {n|0|t|qt}->space; whitespace collapsed. NOTE: Python does NOT strip backticks here
     * (callers unwrap first) — same here.
     */
    fun stripAllTags(text: String): String {
        var cur = stripTranslatorNotes(text).first
        var prev: String?
        do {
            prev = cur
            cur = Regex("""\{ruby:([^{}:]+):[^{}]*\}""").replace(cur, "$1")
            cur = Regex("""\{(?:p|e|f|c|a|m|o|g|y|n|loghint):[^{}:]*:([^{}]*)\}""").replace(cur, "$1")
            cur = Regex("""\{(?:i|nobr|nobreak):([^{}]*)\}""").replace(cur, "$1")
            cur = Regex("""\{(?:n|0|t|qt)\}""").replace(cur, " ")
        } while (prev != cur)
        return Regex("""\s+""").replace(cur, " ").trim()
    }

    /** common.extract_tag_signatures — same walk/semantics as Python. */
    fun extractTagSignatures(innerText: String): List<String> {
        val cleaned = stripTranslatorNotes(innerText).first
        val sigs = mutableListOf<String>()
        var i = 0
        val n = cleaned.length
        while (i < n) {
            if (cleaned[i] == '{') {
                var j = i + 1
                while (j < n && cleaned[j] != ':' && cleaned[j] != '}') j++
                val tagName = cleaned.substring(i + 1, j)
                if (j < n && cleaned[j] == '}') {
                    sigs.add("{$tagName}")
                } else if (j < n && cleaned[j] == ':') {
                    if (tagName in PARAM_TAGS) {
                        var k = j + 1
                        while (k < n && cleaned[k] != ':' && cleaned[k] != '}') k++
                        var param = cleaned.substring(j + 1, k)
                        if (tagName == "c") param = param.lowercase()
                        sigs.add("{$tagName:$param}")
                    } else {
                        sigs.add("{$tagName:}")
                    }
                }
            }
            i++
        }
        return sigs
    }

    /** common.iter_balanced_tags (subset used by extract_jp_inline_spans). */
    private data class BalancedTag(val raw: String, val name: String, val payload: String, val start: Int)

    private fun iterBalancedTags(text: String): List<BalancedTag> {
        val results = mutableListOf<BalancedTag>()
        val stack = mutableListOf<Int>()
        for (i in text.indices) {
            when (text[i]) {
                '{' -> stack.add(i)
                '}' -> if (stack.isNotEmpty()) {
                    val start = stack.removeAt(stack.size - 1)
                    val raw = text.substring(start, i + 1)
                    val body = raw.substring(1, raw.length - 1)
                    if (body.startsWith("FIXME")) {
                        results.add(BalancedTag(raw, "FIXME", body, start))
                    } else {
                        val colon = body.indexOf(':')
                        val name = if (colon >= 0) body.substring(0, colon) else body
                        val payload = if (colon >= 0) body.substring(colon + 1) else ""
                        results.add(BalancedTag(raw, name, payload, start))
                    }
                }
            }
        }
        return results.sortedBy { it.start }
    }

    /** common.extract_jp_inline_spans: balanced walk, p payload first part in {0,4}, raw text, SORTED. */
    fun extractJpInlineSpans(innerText: String): List<String> =
        iterBalancedTags(innerText)
            .filter { it.name == "p" }
            .mapNotNull { tag ->
                val parts = tag.payload.split(":", limit = 2)
                if (parts.size == 2 && (parts[0] == "0" || parts[0] == "4")) tag.raw else null
            }
            .sorted()

    /** common.extract_bracket_tokens */
    fun extractBracketTokens(innerText: String): List<String> =
        Regex("""\[([^\]]+)\]""").findAll(innerText).map { it.groupValues[1] }.toList()

    private fun multisetMinus(a: List<String>, b: List<String>): List<String> {
        val counts = b.groupingBy { it }.eachCount().toMutableMap()
        val out = mutableListOf<String>()
        for (x in a) {
            val c = counts[x] ?: 0
            if (c > 0) counts[x] = c - 1 else out.add(x)
        }
        return out
    }

    /** check_chunk.validate_chunk over in-memory packet + result map. Order & messages = Python. */
    @JvmStatic
    fun validate(packet: Packet, outMap: Map<Int, String>): List<String> {
        val errors = mutableListOf<String>()
        for (it in packet.items) {
            val ln = it.line
            if (ln !in outMap) {
                errors.add("L$ln: missing translation entry")
                continue
            }
            val idnRaw = outMap[ln] ?: ""
            val enRaw = it.en

            if (enRaw.isEmpty()) {
                if (idnRaw.isNotEmpty()) errors.add("L$ln: expected empty string for blank source line")
                continue
            }
            if (idnRaw.isEmpty()) {
                errors.add("L$ln: empty translation for non-empty source")
                continue
            }
            if (idnRaw != idnRaw.trimEnd(' ', '\t', '\r', '\n')) {
                errors.add("L$ln: trailing whitespace outside backticks")
            }
            val idnU = unwrapBackticks(idnRaw)
            val enU = unwrapBackticks(enRaw)

            if (it.hasBackticks && !idnU.hasBackticks) {
                errors.add("L$ln: must start and end with single backtick `...`")
            }
            if ('`' in idnU.inner) errors.add("L$ln: stray backtick inside text")
            if (idnU.trailSpace && !(it.classification == "NON_TRANSLATABLE" && idnRaw == enRaw)) {
                errors.add("L$ln: remove trailing space inside closing backtick")
            }
            if (enU.leadSpace && !idnU.leadSpace) {
                errors.add("L$ln: source starts with leading space inside backtick ([LEAD_SP]) -> preserve leading space")
            }
            for (leak in LEAKS) {
                if (leak in idnU.inner) errors.add("L$ln: forbidden tag $leak in output")
            }
            val enClean = stripTranslatorNotes(enU.inner).first
            val enSigs = extractTagSignatures(enU.inner)
            val idnSigs = extractTagSignatures(idnU.inner)
            if (enSigs.groupingBy { it }.eachCount() != idnSigs.groupingBy { it }.eachCount()) {
                val missing = multisetMinus(enSigs, idnSigs)
                val extra = multisetMinus(idnSigs, enSigs)
                errors.add("L$ln: tag mismatch — missing=$missing, extra=$extra")
            }
            if (extractJpInlineSpans(enU.inner) != extractJpInlineSpans(idnU.inner)) {
                errors.add("L$ln: Japanese inline span {p:0:...}/{p:4:...} altered")
            }
            if (extractBracketTokens(enClean).groupingBy { it }.eachCount() !=
                extractBracketTokens(idnU.inner).groupingBy { it }.eachCount()) {
                errors.add("L$ln: bracket token mismatch")
            }
            val plainIdn = stripAllTags(idnU.inner)
            for (b in BANNED) {
                if (b.regex.containsMatchIn(plainIdn)) {
                    errors.add("L$ln: banned/flagged term [${b.label}] -> ${b.advice}")
                }
            }
        }
        return errors
    }

    fun validate(packet: Packet, result: ChunkResult): List<String> = validate(packet, result.toMap())

    /** Errors for a single line (editor realtime badges). */
    fun validateLine(packet: Packet, item: PacketItem, outMap: Map<Int, String>): List<String> =
        validate(Packet(packet.meta, listOf(item)), outMap)
}
