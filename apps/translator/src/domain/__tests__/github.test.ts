import { GitHubClient } from '../github'
import { FakeTokenStore } from '../fake'

function jsonResponse(status: number, body: unknown, headers: Record<string, string> = {}): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json', ...headers },
  })
}

describe('GitHubClient (fetch port)', () => {
  it('pushChunkResult PUT ke path draft dengan sha dan satu retry pada 500', async () => {
    const tokenStore = new FakeTokenStore()
    await tokenStore.save('tok123')
    const calls: { url: string; method: string; body: string }[] = []
    let putCount = 0
    const fetchFn = async (input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
      const url = String(input)
      const method = init?.method ?? 'GET'
      const bodyText = typeof init?.body === 'string' ? init.body : ''
      calls.push({ url, method, body: bodyText })
      if (method === 'GET') {
        return jsonResponse(404, { message: 'Not Found' })
      }
      putCount++
      if (putCount === 1) {
        return jsonResponse(500, { message: 'boom' })
      }
      return jsonResponse(201, { content: { sha: 'abc' } })
    }
    const client = new GitHubClient(tokenStore, '', fetchFn as typeof fetch)
    const path = 'translation/draft/chunks/ep1/umi1_1_chunk_001.json'
    await client.pushChunkResult(path, '{"items":[]}', 'translate(umi1_1 chunk 1): 0 baris')

    const puts = calls.filter((call) => call.method === 'PUT')
    expect(puts).toHaveLength(2)
    for (const put of puts) {
      expect(put.url).toContain(encodeURIComponent('translation'))
      expect(put.url).toContain('umi1_1_chunk_001.json')
      const payload = JSON.parse(put.body) as Record<string, string>
      expect(payload.message).toBe('translate(umi1_1 chunk 1): 0 baris')
      expect(payload.branch).toBe('main')
      expect(payload.sha).toBeUndefined()
      expect(typeof payload.content).toBe('string')
    }
  })

  it('getFileSha mengembalikan null pada 404', async () => {
    const tokenStore = new FakeTokenStore()
    const fetchFn = async (): Promise<Response> => jsonResponse(404, { message: 'Not Found' })
    const client = new GitHubClient(tokenStore, '', fetchFn as typeof fetch)
    await expect(client.getFileSha('translation/draft/chunks/ep1/x.json')).resolves.toBeNull()
  })

  it('getFileSha melempar pada error selain 404', async () => {
    const tokenStore = new FakeTokenStore()
    const fetchFn = async (): Promise<Response> => jsonResponse(500, { message: 'boom' })
    const client = new GitHubClient(tokenStore, '', fetchFn as typeof fetch)
    await expect(client.getFileSha('x.json')).rejects.toThrow('GitHub API 500')
  })

  it('pushChunkResult tidak retry pada rate limit', async () => {
    const tokenStore = new FakeTokenStore()
    let putCount = 0
    const fetchFn = async (_input: RequestInfo | URL, init?: RequestInit): Promise<Response> => {
      if ((init?.method ?? 'GET') === 'GET') {
        return jsonResponse(404, { message: 'Not Found' })
      }
      putCount++
      return jsonResponse(403, { message: 'API rate limit exceeded' })
    }
    const client = new GitHubClient(tokenStore, '', fetchFn as typeof fetch)
    await expect(
      client.pushChunkResult('translation/draft/chunks/ep1/x.json', '{}', 'translate(x)'),
    ).rejects.toThrow('rate limit')
    expect(putCount).toBe(1)
  })
})
