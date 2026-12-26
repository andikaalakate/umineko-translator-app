import type { Ports } from './ports'
import { ProjectStore, type ProjectStorage } from './projectStoreCore'
import type { TokenStore } from './tokenStoreCore'
import { GitHubClient } from './github'

export class FakeTokenStore implements TokenStore {
  private token: string | null = null

  async save(token: string): Promise<void> {
    this.token = token
  }

  async load(): Promise<string | null> {
    return this.token !== null && this.token.trim().length > 0 ? this.token : null
  }

  async clear(): Promise<void> {
    this.token = null
  }

  async hasToken(): Promise<boolean> {
    return (await this.load()) !== null
  }
}

export class FakeProjectStorage implements ProjectStorage {
  readonly files = new Map<string, string>()

  async read(key: string): Promise<string | null> {
    return this.files.get(key) ?? null
  }

  async write(key: string, text: string): Promise<void> {
    this.files.set(key, text)
  }
}

export interface RecordedPut {
  path: string
  contentText: string
  message: string
  sha: string | null
}

export class FakeGitHubClient extends GitHubClient {
  readonly puts: RecordedPut[] = []
  readonly shas = new Map<string, string>()

  constructor(tokenStore: TokenStore, clientId = '') {
    super(tokenStore, clientId, async () => {
      throw new Error('FakeGitHubClient: fetch tidak boleh dipanggil')
    })
  }

  override async getFileSha(path: string): Promise<string | null> {
    return this.shas.get(path) ?? null
  }

  override async putFile(
    path: string,
    contentText: string,
    message: string,
    sha: string | null = null,
  ): Promise<string> {
    this.puts.push({ path, contentText, message, sha })
    return '{}'
  }
}

export function makeFakePorts(clientId = ''): {
  ports: Ports
  tokenStore: FakeTokenStore
  projectStorage: FakeProjectStorage
  github: FakeGitHubClient
} {
  const tokenStore = new FakeTokenStore()
  const projectStorage = new FakeProjectStorage()
  const github = new FakeGitHubClient(tokenStore, clientId)
  return {
    ports: {
      tokenStore,
      github,
      projectStore: new ProjectStore(projectStorage),
    },
    tokenStore,
    projectStorage,
    github,
  }
}
