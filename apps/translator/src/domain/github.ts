import { parsePacket, parsePacketIndex, type Packet, type PacketIndex } from './models'
import { parseTasksYaml, type TasksEntry } from './tasksYaml'
import type { TokenStore } from './tokenStoreCore'

// Port GitHubClient.kt: OAuth Device Flow + Contents API untuk
// andikaalakate/umineko-idn-translation-work. client_id dari extra config
// (publik; "" berarti device flow nonaktif, token manual tetap jalan).

export const WORK_REPO = 'andikaalakate/umineko-idn-translation-work'

export interface DeviceCode {
  deviceCode: string
  userCode: string
  verificationUri: string
  intervalSec: number
}

export type PollResult =
  | { kind: 'success'; token: string }
  | { kind: 'pending' }
  | { kind: 'slow_down'; newIntervalSec: number }
  | { kind: 'failed'; message: string }

export class GitHubException extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'GitHubException'
  }
}

function base64Utf8(text: string): string {
  const bytes = new TextEncoder().encode(text)
  let binary = ''
  const chunk = 0x8000
  for (let i = 0; i < bytes.length; i += chunk) {
    const slice = bytes.subarray(i, i + chunk)
    binary += String.fromCharCode(...slice)
  }
  return btoa(binary)
}

function contentsUrl(path: string): string {
  const encoded = path
    .split('/')
    .map((segment) => encodeURIComponent(segment))
    .join('/')
  return `https://api.github.com/repos/${WORK_REPO}/contents/${encoded}`
}

function jsonStringField(body: string, key: string): string {
  try {
    const parsed = JSON.parse(body) as Record<string, unknown>
    const value = parsed[key]
    return typeof value === 'string' ? value : ''
  } catch {
    return ''
  }
}

function jsonNumberField(body: string, key: string): number | null {
  try {
    const parsed = JSON.parse(body) as Record<string, unknown>
    const value = parsed[key]
    return typeof value === 'number' ? value : null
  } catch {
    return null
  }
}

interface ExecuteResult {
  status: number
  body: string
}

export class GitHubClient {
  readonly workRepo = WORK_REPO

  constructor(
    private readonly tokenStore: TokenStore,
    private readonly clientId: string,
    private readonly fetchFn: typeof fetch = fetch,
  ) {}

  private async authHeaders(acceptRaw: boolean): Promise<Record<string, string>> {
    const headers: Record<string, string> = {
      Accept: acceptRaw ? 'application/vnd.github.raw+json' : 'application/vnd.github+json',
      'X-GitHub-Api-Version': '2022-11-28',
    }
    const token = await this.tokenStore.load()
    if (token) {
      headers.Authorization = `Bearer ${token}`
    }
    return headers
  }

  private async executeText(responsePromise: Promise<Response>): Promise<ExecuteResult> {
    const response = await responsePromise
    const body = await response.text()
    const rateLimited =
      response.status === 403 &&
      (response.headers.get('X-RateLimit-Remaining') === '0' ||
        body.toLowerCase().includes('rate limit'))
    if (rateLimited) {
      throw new GitHubException('GitHub rate limit tercapai. Coba lagi nanti.')
    }
    if (response.status < 200 || response.status > 299) {
      throw new GitHubException(`GitHub API ${response.status}: ${body.slice(0, 300)}`)
    }
    return { status: response.status, body }
  }

  async startDeviceFlow(): Promise<DeviceCode> {
    if (this.clientId.trim().length === 0) {
      throw new GitHubException('client_id kosong (extra.githubClientId belum diisi owner)')
    }
    const form = new FormData()
    form.set('client_id', this.clientId)
    form.set('scope', 'repo')
    const { body } = await this.executeText(
      this.fetchFn('https://github.com/login/device/code', {
        method: 'POST',
        headers: { Accept: 'application/json' },
        body: form,
      }),
    )
    const error = jsonStringField(body, 'error')
    if (error.length > 0) {
      const description = jsonStringField(body, 'error_description')
      throw new GitHubException(`Device flow gagal: ${description.length > 0 ? description : error}`)
    }
    const verificationUri =
      jsonStringField(body, 'verification_uri') || jsonStringField(body, 'verification_url')
    return {
      deviceCode: jsonStringField(body, 'device_code'),
      userCode: jsonStringField(body, 'user_code'),
      verificationUri,
      intervalSec: jsonNumberField(body, 'interval') ?? 5,
    }
  }

  async pollDeviceFlow(deviceCode: string): Promise<PollResult> {
    const form = new FormData()
    form.set('client_id', this.clientId)
    form.set('device_code', deviceCode)
    form.set('grant_type', 'urn:ietf:params:oauth:grant-type:device_code')
    try {
      const { body } = await this.executeText(
        this.fetchFn('https://github.com/login/oauth/access_token', {
          method: 'POST',
          headers: { Accept: 'application/json' },
          body: form,
        }),
      )
      const error = jsonStringField(body, 'error')
      if (error.length === 0) {
        const token = jsonStringField(body, 'access_token')
        if (token.length > 0) {
          await this.tokenStore.save(token)
          return { kind: 'success', token }
        }
        return { kind: 'failed', message: 'Respons token kosong.' }
      }
      if (error === 'authorization_pending') {
        return { kind: 'pending' }
      }
      if (error === 'slow_down') {
        return { kind: 'slow_down', newIntervalSec: (jsonNumberField(body, 'interval') ?? 5) + 5 }
      }
      if (error === 'access_denied') {
        return { kind: 'failed', message: 'Akses ditolak pengguna.' }
      }
      if (error === 'expired_token') {
        return { kind: 'failed', message: 'Kode kedaluwarsa. Mulai ulang login.' }
      }
      const description = jsonStringField(body, 'error_description')
      return { kind: 'failed', message: description.length > 0 ? description : error }
    } catch (error) {
      if (error instanceof GitHubException) {
        return { kind: 'failed', message: error.message }
      }
      throw error
    }
  }

  async getRawFile(path: string): Promise<string> {
    const headers = await this.authHeaders(true)
    const { body } = await this.executeText(this.fetchFn(contentsUrl(path), { headers }))
    return body
  }

  async getPacket(path: string): Promise<Packet> {
    const text = await this.getRawFile(path)
    return parsePacket(JSON.parse(text) as unknown)
  }

  async getPacketIndex(path: string): Promise<PacketIndex> {
    const text = await this.getRawFile(path)
    return parsePacketIndex(JSON.parse(text) as unknown)
  }

  async getTasksYaml(): Promise<TasksEntry[]> {
    return parseTasksYaml(await this.getRawFile('tasks.yaml'))
  }

  async getFileSha(path: string): Promise<string | null> {
    try {
      const headers = await this.authHeaders(false)
      const { body } = await this.executeText(this.fetchFn(contentsUrl(path), { headers }))
      const sha = jsonStringField(body, 'sha')
      return sha.length > 0 ? sha : null
    } catch (error) {
      if (error instanceof GitHubException && error.message.includes('404')) {
        return null
      }
      throw error
    }
  }

  async putFile(
    path: string,
    contentText: string,
    message: string,
    sha: string | null = null,
  ): Promise<string> {
    const token = (await this.tokenStore.load()) ?? ''
    const payload: Record<string, string> = {
      message,
      content: base64Utf8(contentText),
      branch: 'main',
    }
    if (sha !== null && sha.length > 0) {
      payload.sha = sha
    }
    const { body } = await this.executeText(
      this.fetchFn(contentsUrl(path), {
        method: 'PUT',
        headers: {
          Authorization: `Bearer ${token}`,
          Accept: 'application/vnd.github+json',
          'X-GitHub-Api-Version': '2022-11-28',
          'Content-Type': 'application/json',
        },
        body: JSON.stringify(payload),
      }),
    )
    return body
  }

  async pushChunkResult(path: string, resultJson: string, message: string): Promise<void> {
    let lastError: unknown = null
    for (let attempt = 0; attempt < 2; attempt++) {
      try {
        const sha = await this.getFileSha(path)
        await this.putFile(path, resultJson, message, sha)
        return
      } catch (error) {
        if (error instanceof GitHubException && error.message.toLowerCase().includes('rate limit')) {
          throw error
        }
        if (attempt === 1) {
          throw error
        }
        lastError = error
      }
    }
    throw lastError instanceof Error ? lastError : new Error('push gagal')
  }
}
