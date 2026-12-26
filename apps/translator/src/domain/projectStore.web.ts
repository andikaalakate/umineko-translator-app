import type { ProjectStorage } from './projectStoreCore'

export const projectStorage: ProjectStorage = {
  async read(key: string): Promise<string | null> {
    return globalThis.localStorage.getItem(`draft:${key}`)
  },
  async write(key: string, text: string): Promise<void> {
    globalThis.localStorage.setItem(`draft:${key}`, text)
  },
}
