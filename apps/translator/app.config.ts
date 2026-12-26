import type { ExpoConfig } from 'expo/config'

export default function ({ config }: { config: ExpoConfig }): ExpoConfig {
  return {
    ...config,
    name: 'Umineko Translator',
    slug: 'umineko-translator',
    version: '1.0.0',
    orientation: 'default',
    icon: './assets/icon.png',
    userInterfaceStyle: 'automatic',
    scheme: 'umineko-translator',
    experiments: {
      typedRoutes: true,
    },
    android: {
      ...config.android,
      package: 'id.umineko.translator',
      predictiveBackGestureEnabled: false,
    },
    web: {
      ...config.web,
      bundler: 'metro',
      favicon: './assets/favicon.png',
    },
    plugins: ['expo-router', 'expo-secure-store', './withUminekoAndroid'],
    extra: {
      ...config.extra,
      githubClientId: 'Ov23lifs2XoirLYfXi9N',
      eas: {
        projectId: '',
      },
    },
  }
}
