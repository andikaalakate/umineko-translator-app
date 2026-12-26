import type { GitHubClient } from './github'
import type { ProjectStore } from './projectStore'
import type { TokenStore } from './tokenStore'

export interface Ports {
  tokenStore: TokenStore
  github: GitHubClient
  projectStore: ProjectStore
}
