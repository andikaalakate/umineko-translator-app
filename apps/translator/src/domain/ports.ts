import type { GitHubClient } from './github'
import type { ProjectStore } from './projectStoreCore'
import type { TokenStore } from './tokenStoreCore'

export interface Ports {
  tokenStore: TokenStore
  github: GitHubClient
  projectStore: ProjectStore
}
