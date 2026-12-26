// Fallback tsc resolution. Metro memilih saveText.native.ts (Android/iOS)
// atau saveText.web.ts (web) untuk import extensionless.
export { saveText } from './saveText.native'
