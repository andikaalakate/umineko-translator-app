import Constants from 'expo-constants'
import { GitHubClient } from './github'
import { ProjectStore } from './projectStoreCore'
import { projectStorage as webProjectStorage } from './projectStore.web'
import { tokenStore } from './tokenStore.web'
import type { Ports } from './ports'

const clientId =
  typeof Constants.expoConfig?.extra?.githubClientId === 'string'
    ? Constants.expoConfig.extra.githubClientId
    : ''

export const ports: Ports = {
  tokenStore,
  github: new GitHubClient(tokenStore, clientId),
  projectStore: new ProjectStore(webProjectStorage),
}

export const githubClientId = clientId
