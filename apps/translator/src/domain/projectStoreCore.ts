import type { UtProject } from './models'
import { parseUtProject, utProjectToJson } from './models'

export interface ProjectStorage {
  read(key: string): Promise<string | null>
  write(key: string, text: string): Promise<void>
}

export function sanitizeRelpath(packetRelpath: string): string {
  return packetRelpath.replace(/[^A-Za-z0-9._-]/g, '_')
}

export class ProjectStore {
  constructor(private readonly storage: ProjectStorage) {}

  private keyFor(packetRelpath: string): string {
    return sanitizeRelpath(packetRelpath)
  }

  async saveDraft(project: UtProject): Promise<void> {
    const withTime: UtProject = {
      version: project.version,
      packet_relpath: project.packet_relpath,
      results: project.results,
      saved_at: new Date().toISOString(),
    }
    await this.storage.write(this.keyFor(project.packet_relpath), utProjectToJson(withTime))
  }

  async loadDraft(packetRelpath: string): Promise<UtProject | null> {
    const text = await this.storage.read(this.keyFor(packetRelpath))
    if (text === null) {
      return null
    }
    try {
      return parseUtProject(JSON.parse(text) as unknown)
    } catch {
      return null
    }
  }

  projectToJson(project: UtProject): string {
    return utProjectToJson(project)
  }
}

