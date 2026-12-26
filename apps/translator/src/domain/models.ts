// Port persis Models.kt (Android lama). Nama field JSON snake_case dipertahankan.
export interface ContextLine {
  line: number
  speaker_id: string
  en: string
  idn: string | null
}

export interface SpeakerInfo {
  name: string
  role: string
  voice_profile: string
}

export interface GlossaryHit {
  source: string
  target: string
  category: string
  status: string
  notes: string
}

export interface TmMatch {
  translation: string
  speaker: string
  chapter: string
  confidence: number
}

export interface PacketItem {
  line: number
  game_line: number | null
  game_cmd: string
  label: string
  scene_comment: string
  speaker_id: string
  speaker_name: string
  context_type: string
  classification: string
  status: string
  has_backticks: boolean
  lead_space_inside: boolean
  entry_brace_depth: number
  en: string
  en_clean: string
  jp: string
  existing_idn: string
  tags_required: string[]
  jp_inline_spans: string[]
  brackets_required: string[]
  translator_notes: string[]
  tm_matches: TmMatch[]
}

export interface PacketMeta {
  episode: string
  file: string
  chunk_index: number
  total_chunks: number
  line_start: number
  line_end: number
  entry_count: number
  translatable_count: number
  prev_context: ContextLine[]
  next_context: ContextLine[]
  speakers_in_chunk: Record<string, SpeakerInfo>
  matched_glossary: GlossaryHit[]
}

export interface Packet {
  meta: PacketMeta
  items: PacketItem[]
}

export interface ChunkResultItem {
  line: number
  idn: string
}

export interface ChunkResult {
  items: ChunkResultItem[]
}

export interface PacketIndex {
  episode: string
  file: string
  total_lines: number
  chunks: number
  packets: string[]
}

export interface TasksEntry {
  episode: string
  file: string
  chapter: string
  status: string
  translator: string
  updatedAt: string
}

export interface UtProject {
  version: number
  packet_relpath: string
  results: Record<number, string>
  saved_at: string
}

export function isNonTranslatable(item: PacketItem): boolean {
  return item.classification === 'NON_TRANSLATABLE'
}

function str(v: unknown): string {
  return typeof v === 'string' ? v : ''
}

function num(v: unknown): number {
  return typeof v === 'number' && Number.isFinite(v) ? v : 0
}

function bool(v: unknown, fallback: boolean): boolean {
  return typeof v === 'boolean' ? v : fallback
}

function strArr(v: unknown): string[] {
  return Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string') : []
}

function obj(v: unknown): Record<string, unknown> {
  return v !== null && typeof v === 'object' && !Array.isArray(v)
    ? (v as Record<string, unknown>)
    : {}
}

function arr(v: unknown): Record<string, unknown>[] {
  return Array.isArray(v)
    ? v.map((x) => obj(x))
    : []
}

export function parseContextLine(v: unknown): ContextLine {
  const o = obj(v)
  return {
    line: num(o.line),
    speaker_id: str(o.speaker_id),
    en: str(o.en),
    idn: typeof o.idn === 'string' ? o.idn : null,
  }
}

export function parseSpeakerInfo(v: unknown): SpeakerInfo {
  const o = obj(v)
  return {
    name: str(o.name),
    role: str(o.role),
    voice_profile: str(o.voice_profile),
  }
}

export function parseGlossaryHit(v: unknown): GlossaryHit {
  const o = obj(v)
  return {
    source: str(o.source),
    target: str(o.target),
    category: str(o.category),
    status: str(o.status),
    notes: str(o.notes),
  }
}

export function parseTmMatch(v: unknown): TmMatch {
  const o = obj(v)
  return {
    translation: str(o.translation),
    speaker: str(o.speaker),
    chapter: str(o.chapter),
    confidence: num(o.confidence),
  }
}

export function parsePacketItem(v: unknown): PacketItem {
  const o = obj(v)
  return {
    line: num(o.line),
    game_line: typeof o.game_line === 'number' ? o.game_line : null,
    game_cmd: str(o.game_cmd),
    label: str(o.label),
    scene_comment: str(o.scene_comment),
    speaker_id: str(o.speaker_id),
    speaker_name: str(o.speaker_name),
    context_type: str(o.context_type),
    classification: str(o.classification),
    status: str(o.status),
    has_backticks: bool(o.has_backticks, true),
    lead_space_inside: bool(o.lead_space_inside, false),
    entry_brace_depth: num(o.entry_brace_depth),
    en: str(o.en),
    en_clean: str(o.en_clean),
    jp: str(o.jp),
    existing_idn: str(o.existing_idn),
    tags_required: strArr(o.tags_required),
    jp_inline_spans: strArr(o.jp_inline_spans),
    brackets_required: strArr(o.brackets_required),
    translator_notes: strArr(o.translator_notes),
    tm_matches: arr(o.tm_matches).map(parseTmMatch),
  }
}

export function parsePacketMeta(v: unknown): PacketMeta {
  const o = obj(v)
  const speakers: Record<string, SpeakerInfo> = {}
  const rawSpeakers = obj(o.speakers_in_chunk)
  for (const key of Object.keys(rawSpeakers)) {
    speakers[key] = parseSpeakerInfo(rawSpeakers[key])
  }
  return {
    episode: str(o.episode),
    file: str(o.file),
    chunk_index: num(o.chunk_index),
    total_chunks: num(o.total_chunks),
    line_start: num(o.line_start),
    line_end: num(o.line_end),
    entry_count: num(o.entry_count),
    translatable_count: num(o.translatable_count),
    prev_context: arr(o.prev_context).map(parseContextLine),
    next_context: arr(o.next_context).map(parseContextLine),
    speakers_in_chunk: speakers,
    matched_glossary: arr(o.matched_glossary).map(parseGlossaryHit),
  }
}

export function parsePacket(json: unknown): Packet {
  const o = obj(json)
  const items = Array.isArray(o.items) ? o.items : []
  return {
    meta: parsePacketMeta(o.meta),
    items: items.map(parsePacketItem),
  }
}

export function parsePacketIndex(json: unknown): PacketIndex {
  const o = obj(json)
  return {
    episode: str(o.episode),
    file: str(o.file),
    total_lines: num(o.total_lines),
    chunks: num(o.chunks),
    packets: strArr(o.packets),
  }
}

export function chunkResultOf(result: ChunkResult): Map<number, string> {
  const map = new Map<number, string>()
  for (const item of result.items) {
    map.set(item.line, item.idn)
  }
  return map
}

export function chunkResultToJson(result: ChunkResult): string {
  const items = [...result.items]
    .sort((a, b) => a.line - b.line)
    .map((item) => ({ line: item.line, idn: item.idn }))
  return JSON.stringify({ items })
}

export function resultMapToChunkResult(map: Map<number, string>): ChunkResult {
  const items = [...map.entries()]
    .sort((a, b) => a[0] - b[0])
    .map(([line, idn]) => ({ line, idn }))
  return { items }
}

export function utProjectToJson(project: UtProject): string {
  const results: Record<string, string> = {}
  const keys = Object.keys(project.results).sort((a, b) => Number(a) - Number(b))
  for (const key of keys) {
    results[key] = project.results[Number(key)] ?? ''
  }
  return JSON.stringify({
    version: project.version,
    packet_relpath: project.packet_relpath,
    results,
    saved_at: project.saved_at,
  })
}

export function parseUtProject(json: unknown): UtProject | null {
  if (json === null || typeof json !== 'object' || Array.isArray(json)) {
    return null
  }
  const o = json as Record<string, unknown>
  const rawResults = obj(o.results)
  const results: Record<number, string> = {}
  for (const key of Object.keys(rawResults)) {
    const n = Number(key)
    if (Number.isFinite(n)) {
      results[n] = str(rawResults[key])
    }
  }
  return {
    version: num(o.version) || 1,
    packet_relpath: str(o.packet_relpath),
    results,
    saved_at: str(o.saved_at),
  }
}
