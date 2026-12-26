import Constants from 'expo-constants'
import { GitHubClient } from './github'
import { ProjectStore } from './projectStoreCore'
import { projectStorage } from './projectStore.native'
import { tokenStore } from './tokenStore.native'
import type { Ports } from './ports'

const clientId =
  typeof Constants.expoConfig?.extra?.githubClientId === 'string'
    ? Constants.expoConfig.extra.githubClientId
    : ''

export const ports: Ports = {
  tokenStore,
  github: new GitHubClient(tokenStore, clientId),
  projectStore: new ProjectStore(projectStorage),
}

export const githubClientId = clientId
