import { createMaterialTheme } from '@rootnative/core/create-theme'

const seed = '#006A6A'

const generated = createMaterialTheme(seed)

export const themes = {
  light: generated.lightTheme,
  dark: generated.darkTheme,
}
