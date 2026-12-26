import type { TasksEntry } from './models'

export type { TasksEntry } from './models'

// Parser subset persis TasksYaml.kt: list of maps dengan key
// episode/file/chapter/status/translator/updated_at, value plain/single-quoted.
const KEYS = new Set(['episode', 'file', 'chapter', 'status', 'translator', 'updated_at'])

function unquote(value: string): string {
  if (value.length >= 2 && value.startsWith("'") && value.endsWith("'")) {
    return value.slice(1, value.length - 1).replace(/''/g, "'")
  }
  if (value.length >= 2 && value.startsWith('"') && value.endsWith('"')) {
    return value.slice(1, value.length - 1)
  }
  return value
}

export function parseTasksYaml(text: string): TasksEntry[] {
  const out: TasksEntry[] = []
  let cur: Record<string, string> = {}

  const flush = (): void => {
    if (Object.keys(cur).length > 0) {
      out.push({
        episode: cur.episode ?? '',
        file: cur.file ?? '',
        // `chapter` key dibaca Kotlin sebagai field chapter; TasksEntry TS sama.
        chapter: cur.chapter ?? '',
        status: cur.status ?? 'belum',
        translator: cur.translator ?? '',
        updatedAt: cur.updated_at ?? '',
      })
      cur = {}
    }
  }

  for (const raw of text.split(/\r?\n/)) {
    const line = raw.replace(/\s+$/, '')
    if (line.trim().length === 0 || line.trimStart().startsWith('#')) {
      continue
    }
    const trimmed = line.trimStart()
    if (trimmed.startsWith('- episode:') || trimmed.startsWith('-episode:')) {
      flush()
      const after = trimmed.slice(trimmed.indexOf('episode:') + 'episode:'.length)
      cur.episode = unquote(after.trim())
      continue
    }
    const match = /^([A-Za-z_]+):\s*(.*)$/.exec(trimmed)
    if (!match) {
      continue
    }
    const key = match[1] ?? ''
    if (KEYS.has(key)) {
      cur[key] = unquote((match[2] ?? '').trim())
    }
  }
  flush()
  return out
}
