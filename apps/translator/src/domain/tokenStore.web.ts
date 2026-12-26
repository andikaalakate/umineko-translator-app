import type { TokenStore } from './tokenStoreCore'

const KEY = 'access_token'

export const tokenStore: TokenStore = {
  async save(token: string): Promise<void> {
    globalThis.localStorage.setItem(KEY, token)
  },
  async load(): Promise<string | null> {
    const value = globalThis.localStorage.getItem(KEY)
    return value !== null && value.trim().length > 0 ? value : null
  },
  async clear(): Promise<void> {
    globalThis.localStorage.removeItem(KEY)
  },
  async hasToken(): Promise<boolean> {
    return (await this.load()) !== null
  },
}
