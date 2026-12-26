import { extractTagSignatures, stripTranslatorNotes, validate } from '../validator'
import type { Packet, PacketItem } from '../models'
import { parsePacketItem } from '../models'

// Port 1:1 ChunkValidatorTest.kt (Android lama). String error persis Python/Kotlin.
function item(
  line: number,
  en: string,
  classification = 'translatable',
  hasBt = true,
): PacketItem {
  return parsePacketItem({ line, classification, has_backticks: hasBt, en, en_clean: en, existing_idn: '' })
}

function validPacket(): Packet {
  return {
    meta: {
      episode: '', file: '', chunk_index: 0, total_chunks: 0, line_start: 0, line_end: 0,
      entry_count: 0, translatable_count: 0, prev_context: [], next_context: [],
      speakers_in_chunk: {}, matched_glossary: [],
    },
    items: [
      item(1, '`Hello.`'),
      item(2, '`Narrator note.`', 'NON_TRANSLATABLE'),
      item(3, '`sound `', 'NON_TRANSLATABLE'),
      item(4, ''),
      item(5, '` lead`'),
      item(6, '`{e:5:Hello}`'),
      item(7, '`{p:4:Asli}`'),
      item(8, '`[foo] Hello.`'),
      item(9, '`Hello {NOTE: draft} world.`'),
    ],
  }
}

function validResult(): Map<number, string> {
  return new Map<number, string>([
    [1, '`Halo.`'],
    [2, '`Narrator note.`'],
    [3, '`sound `'],
    [4, ''],
    [5, '` lanjut`'],
    [6, '`{e:5:Halo}`'],
    [7, '`{p:4:Asli}`'],
    [8, '`[foo] Halo.`'],
    [9, '`Halo dunia.`'],
  ])
}

function errorsWith(mutated: Record<number, string>): string[] {
  const map = validResult()
  for (const [key, value] of Object.entries(mutated)) {
    map.set(Number(key), value)
  }
  return validate(validPacket(), map)
}

function expectError(mutated: Record<number, string>, substring: string): void {
  const errors = errorsWith(mutated)
  expect(errors.some((error) => error.includes(substring))).toBe(true)
  expect(errors.length).toBeGreaterThan(0)
}

describe('ChunkValidator parity (check_chunk.py)', () => {
  it('validResultHasNoErrors', () => {
    expect(validate(validPacket(), validResult())).toEqual([])
  })

  it('missingEntry', () => {
    const map = validResult()
    map.delete(1)
    expect(validate(validPacket(), map)).toContain('L1: missing translation entry')
  })

  it('emptyIdnForNonEmptyEn', () => {
    expectError({ 1: '' }, 'L1: empty translation for non-empty source')
  })

  it('nonEmptyIdnForBlankEn', () => {
    expectError({ 4: 'x' }, 'L4: expected empty string for blank source line')
  })

  it('trailingWhitespaceOutsideBackticks', () => {
    expectError({ 1: '`Halo.` ' }, 'L1: trailing whitespace outside backticks')
  })

  it('missingBackticks', () => {
    expectError({ 1: 'Halo.' }, 'L1: must start and end with single backtick')
  })

  it('strayBacktickInside', () => {
    expectError({ 1: '`Ha`lo.`' }, 'L1: stray backtick inside text')
  })

  it('trailingSpaceInsideBacktickNotExemptForTranslatable', () => {
    expectError({ 1: '`Halo. `' }, 'L1: remove trailing space inside closing backtick')
  })

  it('leadSpaceLost', () => {
    expectError({ 5: '`lanjut`' }, 'L5: source starts with leading space')
  })

  it('noteLeakForbidden', () => {
    expectError({ 1: '`{NOTE: x} Halo.`' }, 'L1: forbidden tag {NOTE: in output')
  })

  it('tagMismatchDroppedEWrap', () => {
    expectError({ 6: '`Halo`' }, 'L6: tag mismatch')
  })

  it('jpSpanAltered', () => {
    expectError({ 7: '`{p:4:Palsu}`' }, 'L7: Japanese inline span')
  })

  it('bracketTokenMismatch', () => {
    expectError({ 8: '`Halo.`' }, 'L8: bracket token mismatch')
  })

  it('bannedTamanEmasHigh', () => {
    expectError({ 1: '`Taman Emas itu.`' }, 'L1: banned/flagged term [Taman Emas]')
  })

  it('bannedLowercaseAndaMedium', () => {
    expectError({ 1: '`anda pergi.`' }, "L1: banned/flagged term [Lowercase 'anda']")
  })

  it('stripTranslatorNotesHelper', () => {
    const [clean, notes] = stripTranslatorNotes('a {NOTE: x {nested}} b')
    expect(clean).toBe('a  b')
    expect(notes).toHaveLength(1)
  })

  it('extractTagSignaturesHelper', () => {
    expect(extractTagSignatures('{e:5:x}{c:RED:y}')).toEqual(['{e:5}', '{c:red}'])
  })
})
