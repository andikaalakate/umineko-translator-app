import type { ChunkResult, Packet, PacketItem } from './models'
import { chunkResultOf } from './models'

// Port lokal pipeline/check_chunk.py:validate_chunk + helper pipeline/common.py
// + BANNED_TERM_RULES pipeline/qa_scanner.py (HIGH/MEDIUM).
// Urutan rule dan string error persis Python/Kotlin: "L<n>: ...".

interface Banned {
  label: string
  regex: RegExp
  advice: string
}

const BANNED: Banned[] = [
  { label: 'Taman Emas', regex: /\btaman emas\b/i, advice: "Gunakan 'Tanah Emas' untuk Golden Land." },
  { label: 'Negeri Emas', regex: /\bnegeri emas\b/i, advice: "Gunakan 'Tanah Emas' untuk Golden Land." },
  { label: 'Dunia Emas', regex: /\bdunia emas\b/i, advice: "Gunakan 'Tanah Emas' untuk Golden Land." },
  { label: 'Perabot', regex: /\bperabot(?:an)?\b/i, advice: "Untuk istilah sihir gunakan 'furnitur', bukan 'perabot'." },
  { label: 'Penyihir Tak Terbatas', regex: /\bpenyihir tak terbatas\b/i, advice: "Gunakan 'Penyihir Tanpa Akhir'." },
  { label: 'Sihir Tak Terbatas', regex: /\bsihir tak terbatas\b/i, advice: "Konsistenkan dengan Tanpa Akhir: 'Sihir Tanpa Akhir'." },
  { label: 'Penyihir Tak Berujung', regex: /\bpenyihir tak berujung\b/i, advice: "Gunakan 'Penyihir Tanpa Akhir'." },
  { label: 'Penyihir Abadi', regex: /\bpenyihir abadi\b/i, advice: "Gunakan 'Penyihir Tanpa Akhir'." },
  {
    label: 'Truth IDN lama (gunakan Red/Blue/Gold Truth)',
    regex: /\b[Kk]ebenaran (?:[Mm]erah|[Bb]iru|[Ee]mas|[Kk]eemasan)\b/,
    advice: 'Kebijakan retensi Inggris: gunakan Red Truth / Blue Truth / Gold(en) Truth.',
  },
  { label: 'Tombak Api Penyucian', regex: /\btombak api penyucian\b/i, advice: "Standar kanon Chiru: 'Tujuh Pasak Api Penyucian'." },
  { label: 'Sakutaro tanpa u', regex: /\bsakutaro\b(?!u)/i, advice: "Standar menu.txt Chiru: 'Sakutarou'." },
  { label: "Lowercase 'anda'", regex: /\banda\b/, advice: "Sapaan formal 'Anda' wajib diawali huruf kapital." },
  { label: 'Spasi sebelum tanda baca', regex: /(?<!\.) [?!,;:]/, advice: 'Hapus spasi berlebih sebelum tanda baca.' },
]

const PARAM_TAGS = new Set(['p', 'e', 'f', 'c', 'a', 'm', 'o', 'g', 'y', 'n', 'loghint'])
const NOTE_TAGS = new Set(['NOTE', 'Comment', 'FIXME'])
const LEAKS = ['{NOTE:', '{Comment:', '{FIXME', '{rubi:']

export interface Unwrapped {
  hasBackticks: boolean
  inner: string
  leadSpace: boolean
  trailSpace: boolean
}

export function unwrapBackticks(raw: string): Unwrapped {
  if (raw.length === 0) {
    return { hasBackticks: false, inner: '', leadSpace: false, trailSpace: false }
  }
  const stripped = raw.replace(/[\r\n]+$/, '')
  if (stripped.length >= 2 && stripped.startsWith('`') && stripped.endsWith('`')) {
    const inner = stripped.slice(1, stripped.length - 1)
    return {
      hasBackticks: true,
      inner,
      leadSpace: inner.startsWith(' '),
      trailSpace: inner.endsWith(' '),
    }
  }
  return {
    hasBackticks: false,
    inner: stripped,
    leadSpace: stripped.startsWith(' '),
    trailSpace: stripped.endsWith(' '),
  }
}

export function stripTranslatorNotes(text: string): [string, string[]] {
  const extracted: string[] = []
  let out = ''
  let i = 0
  const n = text.length
  while (i < n) {
    if (text[i] === '{') {
      let depth = 0
      let j = i
      while (j < n) {
        if (text[j] === '{') {
          depth++
        } else if (text[j] === '}') {
          depth--
          if (depth === 0) break
        }
        j++
      }
      if (j < n && depth === 0) {
        const body = text.slice(i + 1, j)
        const colon = body.indexOf(':')
        const tagName = (colon >= 0 ? body.slice(0, colon) : body).replace(/\?+$/, '')
        if (NOTE_TAGS.has(tagName) || body.startsWith('FIXME')) {
          extracted.push(text.slice(i, j + 1))
          i = j + 1
          continue
        }
      }
    }
    out += text[i]
    i++
  }
  return [out, extracted]
}

export function stripAllTags(text: string): string {
  let cur = stripTranslatorNotes(text)[0]
  let prev = ''
  do {
    prev = cur
    cur = cur.replace(/\{ruby:([^{}:]+):[^{}]*\}/g, '$1')
    cur = cur.replace(/\{(?:p|e|f|c|a|m|o|g|y|n|loghint):[^{}:]*:([^{}]*)\}/g, '$1')
    cur = cur.replace(/\{(?:i|nobr|nobreak):([^{}]*)\}/g, '$1')
    cur = cur.replace(/\{(?:n|0|t|qt)\}/g, ' ')
  } while (prev !== cur)
  return cur.replace(/\s+/g, ' ').trim()
}

export function extractTagSignatures(innerText: string): string[] {
  const cleaned = stripTranslatorNotes(innerText)[0]
  const sigs: string[] = []
  let i = 0
  const n = cleaned.length
  while (i < n) {
    if (cleaned[i] === '{') {
      let j = i + 1
      while (j < n && cleaned[j] !== ':' && cleaned[j] !== '}') j++
      const tagName = cleaned.slice(i + 1, j)
      if (j < n && cleaned[j] === '}') {
        sigs.push(`{${tagName}}`)
      } else if (j < n && cleaned[j] === ':') {
        if (PARAM_TAGS.has(tagName)) {
          let k = j + 1
          while (k < n && cleaned[k] !== ':' && cleaned[k] !== '}') k++
          let param = cleaned.slice(j + 1, k)
          if (tagName === 'c') param = param.toLowerCase()
          sigs.push(`{${tagName}:${param}}`)
        } else {
          sigs.push(`{${tagName}:}`)
        }
      }
    }
    i++
  }
  return sigs
}

interface BalancedTag {
  raw: string
  name: string
  payload: string
  start: number
}

function iterBalancedTags(text: string): BalancedTag[] {
  const results: BalancedTag[] = []
  const stack: number[] = []
  for (let i = 0; i < text.length; i++) {
    if (text[i] === '{') {
      stack.push(i)
    } else if (text[i] === '}' && stack.length > 0) {
      const start = stack.pop() ?? 0
      const raw = text.slice(start, i + 1)
      const body = raw.slice(1, raw.length - 1)
      if (body.startsWith('FIXME')) {
        results.push({ raw, name: 'FIXME', payload: body, start })
      } else {
        const colon = body.indexOf(':')
        results.push({
          raw,
          name: colon >= 0 ? body.slice(0, colon) : body,
          payload: colon >= 0 ? body.slice(colon + 1) : '',
          start,
        })
      }
    }
  }
  return results.sort((a, b) => a.start - b.start)
}

export function extractJpInlineSpans(innerText: string): string[] {
  const spans: string[] = []
  for (const tag of iterBalancedTags(innerText)) {
    if (tag.name !== 'p') continue
    const colon = tag.payload.indexOf(':')
    if (colon < 0) continue
    const head = tag.payload.slice(0, colon)
    const rest = tag.payload.slice(colon + 1)
    if (rest.length === 0) continue
    if (head === '0' || head === '4') spans.push(tag.raw)
  }
  return spans.sort()
}

export function extractBracketTokens(innerText: string): string[] {
  const tokens: string[] = []
  const re = /\[([^\]]+)\]/g
  let match: RegExpExecArray | null
  while ((match = re.exec(innerText)) !== null) {
    tokens.push(match[1] ?? '')
  }
  return tokens
}

function countsOf(values: string[]): Map<string, number> {
  const counts = new Map<string, number>()
  for (const value of values) {
    counts.set(value, (counts.get(value) ?? 0) + 1)
  }
  return counts
}

function sameCounts(a: string[], b: string[]): boolean {
  const countsA = countsOf(a)
  const countsB = countsOf(b)
  if (countsA.size !== countsB.size) return false
  for (const [key, value] of countsA) {
    if (countsB.get(key) !== value) return false
  }
  return true
}

function multisetMinus(a: string[], b: string[]): string[] {
  const counts = countsOf(b)
  const out: string[] = []
  for (const value of a) {
    const remaining = counts.get(value) ?? 0
    if (remaining > 0) {
      counts.set(value, remaining - 1)
    } else {
      out.push(value)
    }
  }
  return out
}

export function validate(packet: Packet, outMap: Map<number, string>): string[] {
  const errors: string[] = []
  for (const item of packet.items) {
    const ln = item.line
    if (!outMap.has(ln)) {
      errors.push(`L${ln}: missing translation entry`)
      continue
    }
    const idnRaw = outMap.get(ln) ?? ''
    const enRaw = item.en

    if (enRaw.length === 0) {
      if (idnRaw.length > 0) {
        errors.push(`L${ln}: expected empty string for blank source line`)
      }
      continue
    }
    if (idnRaw.length === 0) {
      errors.push(`L${ln}: empty translation for non-empty source`)
      continue
    }
    if (idnRaw !== idnRaw.replace(/[ \t\r\n]+$/, '')) {
      errors.push(`L${ln}: trailing whitespace outside backticks`)
    }
    const idnU = unwrapBackticks(idnRaw)
    const enU = unwrapBackticks(enRaw)

    if (item.has_backticks && !idnU.hasBackticks) {
      errors.push(`L${ln}: must start and end with single backtick \`...\``)
    }
    if (idnU.inner.includes('`')) {
      errors.push(`L${ln}: stray backtick inside text`)
    }
    if (idnU.trailSpace && !(item.classification === 'NON_TRANSLATABLE' && idnRaw === enRaw)) {
      errors.push(`L${ln}: remove trailing space inside closing backtick`)
    }
    if (enU.leadSpace && !idnU.leadSpace) {
      errors.push(
        `L${ln}: source starts with leading space inside backtick ([LEAD_SP]) -> preserve leading space`,
      )
    }
    for (const leak of LEAKS) {
      if (idnU.inner.includes(leak)) {
        errors.push(`L${ln}: forbidden tag ${leak} in output`)
      }
    }
    const enClean = stripTranslatorNotes(enU.inner)[0]
    const enSigs = extractTagSignatures(enU.inner)
    const idnSigs = extractTagSignatures(idnU.inner)
    if (!sameCounts(enSigs, idnSigs)) {
      const missing = multisetMinus(enSigs, idnSigs)
      const extra = multisetMinus(idnSigs, enSigs)
      errors.push(`L${ln}: tag mismatch — missing=[${missing.join(', ')}], extra=[${extra.join(', ')}]`)
    }
    const enSpans = extractJpInlineSpans(enU.inner)
    const idnSpans = extractJpInlineSpans(idnU.inner)
    if (enSpans.length !== idnSpans.length || enSpans.some((span, idx) => span !== idnSpans[idx])) {
      errors.push(`L${ln}: Japanese inline span {p:0:...}/{p:4:...} altered`)
    }
    if (!sameCounts(extractBracketTokens(enClean), extractBracketTokens(idnU.inner))) {
      errors.push(`L${ln}: bracket token mismatch`)
    }
    const plainIdn = stripAllTags(idnU.inner)
    for (const banned of BANNED) {
      if (banned.regex.test(plainIdn)) {
        errors.push(`L${ln}: banned/flagged term [${banned.label}] -> ${banned.advice}`)
      }
    }
  }
  return errors
}

export function validateResult(packet: Packet, result: ChunkResult): string[] {
  return validate(packet, chunkResultOf(result))
}

export function validateLine(
  packet: Packet,
  item: PacketItem,
  outMap: Map<number, string>,
): string[] {
  return validate({ meta: packet.meta, items: [item] }, outMap)
}
