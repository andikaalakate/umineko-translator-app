import { Directory, File, Paths } from 'expo-file-system'
import type { ProjectStorage } from './projectStoreCore'

export const projectStorage: ProjectStorage = {
  async read(key: string): Promise<string | null> {
    const dir = new Directory(Paths.document, 'drafts')
    const file = new File(dir, `${key}.utproj`)
    if (!(await file.exists)) {
      return null
    }
    return file.text()
  },
  async write(key: string, text: string): Promise<void> {
    const dir = new Directory(Paths.document, 'drafts')
    await dir.create({ intermediates: true, overwrite: false })
    const file = new File(dir, `${key}.utproj`)
    await file.write(text)
  },
}
