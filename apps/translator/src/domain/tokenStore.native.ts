import * as SecureStore from 'expo-secure-store'
import type { TokenStore } from './tokenStoreCore'

const KEY = 'access_token'

export const tokenStore: TokenStore = {
  async save(token: string): Promise<void> {
    await SecureStore.setItemAsync(KEY, token)
  },
  async load(): Promise<string | null> {
    const value = await SecureStore.getItemAsync(KEY)
    return value !== null && value.trim().length > 0 ? value : null
  },
  async clear(): Promise<void> {
    await SecureStore.deleteItemAsync(KEY)
  },
  async hasToken(): Promise<boolean> {
    return (await this.load()) !== null
  },
}
