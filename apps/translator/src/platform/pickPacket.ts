// Fallback types + tsc resolution. Metro memilih pickPacket.native.ts
// (Android/iOS) atau pickPacket.web.ts (web) untuk import extensionless.
export type { PickedPacket } from './pickPacket.native'
export { pickPacket } from './pickPacket.native'
