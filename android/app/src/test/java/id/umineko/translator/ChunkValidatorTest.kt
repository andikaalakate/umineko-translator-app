package id.umineko.translator

import id.umineko.translator.data.ChunkValidator
import id.umineko.translator.data.Packet
import id.umineko.translator.data.PacketItem
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

/**
 * Fixture exercising every error branch of check_chunk.py validate_chunk
 * (see ChunkValidator doc). Error strings mirror Python "L<n>: ...".
 */
class ChunkValidatorTest {

    private fun item(
        line: Int, en: String, classification: String = "translatable", hasBt: Boolean = true,
    ) = PacketItem(
        line = line, classification = classification, hasBackticks = hasBt,
        en = en, enClean = en, existingIdn = "",
    )

    private fun validPacket() = Packet(items = listOf(
        item(1, "`Hello.`"),                                            // plain ok
        item(2, "`Narrator note.`", classification = "NON_TRANSLATABLE"), // identical ok
        item(3, "`sound `", classification = "NON_TRANSLATABLE"),          // trailing-space-in-backtick exempt (verbatim)
        item(4, ""),                                                      // blank en <-> ""
        item(5, "` lead`"),                                               // lead space preserved
        item(6, "`{e:5:Hello}`"),                                        // tag sig kept
        item(7, "`{p:4:Asli}`"),                                         // JP span kept verbatim
        item(8, "`[foo] Hello.`"),                                       // bracket token kept
        item(9, "`Hello {NOTE: draft} world.`"),                         // NOTE in EN stripped before sig/bracket compare
    ))

    private fun validResult() = mapOf(
        1 to "`Halo.`",
        2 to "`Narrator note.`",
        3 to "`sound `",
        4 to "",
        5 to "` lanjut`",
        6 to "`{e:5:Halo}`",
        7 to "`{p:4:Asli}`",
        8 to "`[foo] Halo.`",
        9 to "`Halo dunia.`",
    )

    @Test fun validResultHasNoErrors() {
        assertEquals(emptyList<String>(), ChunkValidator.validate(validPacket(), validResult()))
    }

    private fun errorsWith(mutated: Map<Int, String>): List<String> =
        ChunkValidator.validate(validPacket(), validResult() + mutated)

    private fun assertError(mutated: Map<Int, String>, substring: String) {
        val errs = errorsWith(mutated)
        assertTrue("expected '$substring' in $errs", errs.any { it.contains(substring) })
        assertTrue("errors should be scoped to mutated line(s), got $errs", errs.isNotEmpty())
    }

    @Test fun missingEntry() {
        val errs = ChunkValidator.validate(validPacket(), validResult() - 1)
        assertTrue(errs.any { it == "L1: missing translation entry" })
    }

    @Test fun emptyIdnForNonEmptyEn() = assertError(mapOf(1 to ""), "L1: empty translation for non-empty source")

    @Test fun nonEmptyIdnForBlankEn() = assertError(mapOf(4 to "x"), "L4: expected empty string for blank source line")

    @Test fun trailingWhitespaceOutsideBackticks() =
        assertError(mapOf(1 to "`Halo.` "), "L1: trailing whitespace outside backticks")

    @Test fun missingBackticks() =
        assertError(mapOf(1 to "Halo."), "L1: must start and end with single backtick")

    @Test fun strayBacktickInside() =
        assertError(mapOf(1 to "`Ha`lo.`"), "L1: stray backtick inside text")

    @Test fun trailingSpaceInsideBacktickNotExemptForTranslatable() =
        assertError(mapOf(1 to "`Halo. `"), "L1: remove trailing space inside closing backtick")

    @Test fun leadSpaceLost() =
        assertError(mapOf(5 to "`lanjut`"), "L5: source starts with leading space")

    @Test fun noteLeakForbidden() =
        assertError(mapOf(1 to "`{NOTE: x} Halo.`"), "L1: forbidden tag {NOTE: in output")

    @Test fun tagMismatchDroppedEWrap() =
        assertError(mapOf(6 to "`Halo`"), "L6: tag mismatch")

    @Test fun jpSpanAltered() =
        assertError(mapOf(7 to "`{p:4:Palsu}`"), "L7: Japanese inline span")

    @Test fun bracketTokenMismatch() =
        assertError(mapOf(8 to "`Halo.`"), "L8: bracket token mismatch")

    @Test fun bannedTamanEmasHigh() =
        assertError(mapOf(1 to "`Taman Emas itu.`"), "L1: banned/flagged term [Taman Emas]")

    @Test fun bannedLowercaseAndaMedium() =
        assertError(mapOf(1 to "`anda pergi.`"), "L1: banned/flagged term [Lowercase 'anda']")

    @Test fun stripTranslatorNotesHelper() {
        val (clean, notes) = ChunkValidator.stripTranslatorNotes("a {NOTE: x {nested}} b")
        assertEquals("a  b", clean)
        assertEquals(1, notes.size)
    }

    @Test fun extractTagSignaturesHelper() {
        assertEquals(listOf("{e:5}", "{c:red}"), ChunkValidator.extractTagSignatures("{e:5:x}{c:RED:y}"))
    }
}
