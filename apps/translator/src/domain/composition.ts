// Fallback untuk tsc/jest (Node): Metro mengganti file ini dengan
// composition.native.ts (Android/iOS) atau composition.web.ts (web)
// berdasarkan resolusi platform extensionless.
export { githubClientId, ports } from './composition.native'
