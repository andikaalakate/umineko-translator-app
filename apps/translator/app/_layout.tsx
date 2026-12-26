import { Slot } from 'expo-router'
import { mdiResolver } from '@rootnative/components/mdi'
import { ThemeProvider } from '@rootnative/core'
import { themes } from '../src/theme'

export default function RootLayout() {
  return (
    <ThemeProvider theme={themes} iconResolver={mdiResolver}>
      <Slot />
    </ThemeProvider>
  )
}
