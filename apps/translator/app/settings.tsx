import { useRouter } from 'expo-router'
import { useEffect, useState } from 'react'
import { StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Button } from '@rootnative/components/button'
import { TextField } from '@rootnative/components/text-field'
import { Typography } from '@rootnative/components/typography'
import { ports, useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'

export default function SettingsScreen() {
  const router = useRouter()
  const message = useAppStore((state) => state.message)
  const clientId = useAppStore((state) => state.githubClientId)
  const loginWithToken = useAppStore((state) => state.loginWithToken)
  const logout = useAppStore((state) => state.logout)

  const [token, setToken] = useState('')
  const [storedMasked, setStoredMasked] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    void ports.tokenStore.load().then((loaded) => {
      if (!cancelled) {
        setStoredMasked(loaded === null ? null : `••••${loaded.slice(-4)}`)
      }
    })
    return () => {
      cancelled = true
    }
  }, [])

  async function saveToken(): Promise<void> {
    await loginWithToken(token)
    setToken('')
    const loaded = await ports.tokenStore.load()
    setStoredMasked(loaded === null ? null : `••••${loaded.slice(-4)}`)
  }

  async function logoutNow(): Promise<void> {
    await logout()
    setStoredMasked(null)
    router.replace('/login')
  }

  return (
    <View style={styles.root}>
      <AppBar
        title={strings.settings.title}
        insetTop
        canGoBack
        onBackPress={() => router.back()}
      />
      <View style={styles.content}>
        <Typography>
          {clientId.trim().length === 0 ? strings.settings.clientIdEmpty : strings.settings.clientIdSet}
        </Typography>
        <Typography>
          {`${strings.settings.tokenStoredPrefix}${storedMasked ?? strings.settings.tokenNone}`}
        </Typography>
        <TextField
          label={strings.settings.newTokenLabel}
          value={token}
          onChangeText={setToken}
          secureTextEntry
          accessibilityLabel={strings.settings.newTokenLabel}
        />
        <Button
          onPress={() => void saveToken()}
          disabled={token.trim().length === 0}
          accessibilityLabel={strings.settings.saveToken}
        >
          {strings.settings.saveToken}
        </Button>
        <Button
          variant="outlined"
          onPress={() => void logoutNow()}
          accessibilityLabel={strings.settings.logout}
        >
          {strings.settings.logout}
        </Button>
        {message !== null ? <Typography color="error">{message}</Typography> : null}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  content: { padding: 16, gap: 12 },
})
