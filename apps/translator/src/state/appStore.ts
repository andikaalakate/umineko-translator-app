import { create } from 'zustand'
import { githubClientId, ports } from '../domain/composition'
import type { Packet, TasksEntry } from '../domain/models'
import { chunkResultToJson, resultMapToChunkResult } from '../domain/models'
import { validate } from '../domain/validator'

export interface AppState {
  loggedIn: boolean
  hydrated: boolean
  loading: boolean
  message: string | null
  tasks: TasksEntry[]
  packet: Packet | null
  packetRelpath: string
  results: Record<number, string>
  taskEntry: TasksEntry | null
  githubClientId: string
  setMessage: (message: string | null) => void
  setLoading: (loading: boolean) => void
  setTasks: (tasks: TasksEntry[]) => void
  hydrate: () => Promise<void>
  loginWithToken: (token: string) => Promise<void>
  logout: () => Promise<void>
  loadTasks: () => Promise<void>
  openPacket: (packet: Packet, relpath: string, task: TasksEntry | null) => Promise<void>
  openPacketByPath: (relpath: string, task: TasksEntry | null) => Promise<void>
  setResult: (line: number, idn: string) => void
  autosave: () => Promise<void>
  resultJson: () => string
  draftPathFor: (packetRelpath: string) => string
  errors: () => string[]
}

let saveTimer: ReturnType<typeof setTimeout> | null = null

export const useAppStore = create<AppState>()((set, get) => ({
  loggedIn: false,
  hydrated: false,
  loading: false,
  message: null,
  tasks: [],
  packet: null,
  packetRelpath: '',
  results: {},
  taskEntry: null,
  githubClientId,

  setMessage: (message) => set({ message }),
  setLoading: (loading) => set({ loading }),
  setTasks: (tasks) => set({ tasks }),

  hydrate: async () => {
    const loggedIn = await ports.tokenStore.hasToken()
    set({ loggedIn, hydrated: true })
  },

  loginWithToken: async (token) => {
    const trimmed = token.trim()
    if (trimmed.length === 0) {
      set({ message: 'Token kosong.' })
      return
    }
    await ports.tokenStore.save(trimmed)
    set({ loggedIn: true, message: null })
  },

  logout: async () => {
    await ports.tokenStore.clear()
    set({ loggedIn: false, packet: null, packetRelpath: '', results: {}, taskEntry: null })
  },

  loadTasks: async () => {
    set({ loading: true })
    try {
      const tasks = await ports.github.getTasksYaml()
      set({ tasks, loading: false })
    } catch (error) {
      set({
        loading: false,
        message: error instanceof Error ? error.message : String(error),
      })
    }
  },

  openPacket: async (packet, relpath, task) => {
    const draft = await ports.projectStore.loadDraft(relpath)
    const results: Record<number, string> = {}
    for (const item of packet.items) {
      const fromDraft = draft?.results[item.line]
      results[item.line] = fromDraft ?? (item.en.length === 0 ? '' : item.existing_idn)
    }
    set({ packet, packetRelpath: relpath, taskEntry: task, results, message: null })
  },

  openPacketByPath: async (relpath, task) => {
    set({ loading: true })
    try {
      const packet = await ports.github.getPacket(relpath)
      await get().openPacket(packet, relpath, task)
      set({ loading: false })
    } catch (error) {
      set({
        loading: false,
        message: error instanceof Error ? error.message : String(error),
      })
    }
  },

  setResult: (line, idn) => {
    set((state) => ({ results: { ...state.results, [line]: idn } }))
    clearTimeout(saveTimer)
    saveTimer = setTimeout(() => {
      void get().autosave()
    }, 500)
  },

  autosave: async () => {
    const state = get()
    if (state.packet === null || state.packetRelpath.length === 0) {
      return
    }
    await ports.projectStore.saveDraft({
      version: 1,
      packet_relpath: state.packetRelpath,
      results: state.results,
      saved_at: '',
    })
  },

  resultJson: () => {
    const state = get()
    const map = new Map<number, string>()
    for (const [key, value] of Object.entries(state.results)) {
      map.set(Number(key), value)
    }
    return chunkResultToJson(resultMapToChunkResult(map))
  },

  draftPathFor: (packetRelpath) => {
    const state = get()
    const parts = packetRelpath.split('/')
    const fromMeta = state.packet?.meta.episode
    const episode =
      fromMeta !== undefined && fromMeta.length > 0 ? fromMeta : (parts[2] ?? '')
    const name = parts[parts.length - 1] ?? ''
    return `translation/draft/chunks/${episode}/${name}`
  },

  errors: () => {
    const state = get()
    if (state.packet === null) {
      return []
    }
    const map = new Map<number, string>()
    for (const [key, value] of Object.entries(state.results)) {
      map.set(Number(key), value)
    }
    return validate(state.packet, map)
  },
}))

export { ports }
