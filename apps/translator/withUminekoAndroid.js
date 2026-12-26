// withUminekoAndroid.js — Umineko Translator durable Android config plugin.
//
// Pola sama dengan withKmErpAndroid.js di keluarga monorepo: penyesuaian
// native yang harus bertahan melewati setiap `expo prebuild` tinggal di
// config plugin lokal ini, bukan edit tangan pada folder android/.
// Saat ini plugin hanya memastikan direktori values untuk resource app ada
// setelah prebuild; penyesuaian Gradle berikutnya ditambah di sini.
const fs = require('node:fs')
const path = require('node:path')
const { withDangerousMod } = require('expo/config-plugins')

function withUminekoAndroid(config) {
  return withDangerousMod(config, [
    'android',
    async (modConfig) => {
      const valuesDir = path.join(
        modConfig.modRequest.projectRoot,
        'android',
        'app',
        'src',
        'main',
        'res',
        'values',
      )
      fs.mkdirSync(valuesDir, { recursive: true })
      return modConfig
    },
  ])
}

module.exports = withUminekoAndroid
