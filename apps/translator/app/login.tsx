import * as Clipboard from 'expo-clipboard'
import { useRouter } from 'expo-router'
import { useEffect, useRef, useState } from 'react'
import { ScrollView, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Button } from '@rootnative/components/button'
import { TextField } from '@rootnative/components/text-field'
import { Typography } from '@rootnative/components/typography'
import { ports, useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'
import { pickPacket } from '../src/platform/pickPacket'

interface DeviceState {
  deviceCode: string
  userCode: string
  verificationUri: string
  intervalSec: number
}

export default function LoginScreen() {
  const router = useRouter()
  const loggedIn = useAppStore((state) => state.loggedIn)
  const message = useAppStore((state) => state.message)
  const setMessage = useAppStore((state) => state.setMessage)
  const loginWithToken = useAppStore((state) => state.loginWithToken)
  const clientId = useAppStore((state) => state.githubClientId)
  const loadTasks = useAppStore((state) => state.loadTasks)
  const openPacket = useAppStore((state) => state.openPacket)

  const [manualToken, setManualToken] = useState('')
  const [device, setDevice] = useState<DeviceState | null>(null)
  const [status, setStatus] = useState('')
  const [busy, setBusy] = useState(false)
  const cancelledRef = useRef(false)

  const deviceFlowEnabled = clientId.trim().length > 0

  useEffect(() => {
    cancelledRef.current = false
    return () => {
      cancelledRef.current = true
    }
  }, [])

  useEffect(() => {
    if (loggedIn) {
      void loadTasks()
      router.replace('/episodes')
    }
  }, [loggedIn, loadTasks, router])

  async function startDeviceFlow(): Promise<void> {
    setBusy(true)
    setStatus(strings.login.requestingCode)
    setMessage(null)
    try {
      const started = await ports.github.startDeviceFlow()
      if (cancelledRef.current) return
      const next: DeviceState = {
        deviceCode: started.deviceCode,
        userCode: started.userCode,
        verificationUri: started.verificationUri,
        intervalSec: started.intervalSec,
      }
      setDevice(next)
      setStatus(`Buka ${next.verificationUri} lalu masukkan ${next.userCode}`)
      let interval = next.intervalSec
      for (;;) {
        await new Promise((resolve) => setTimeout(resolve, interval * 1000))
        if (cancelledRef.current) return
        const result = await ports.github.pollDeviceFlow(next.deviceCode)
        if (cancelledRef.current) return
        if (result.kind === 'success') {
          setStatus(strings.login.loginSuccess)
          break
        }
        if (result.kind === 'pending') {
          setStatus(strings.login.waitingAuth)
          continue
        }
        if (result.kind === 'slow_down') {
          interval = result.newIntervalSec
          setStatus(`Pelankan polling (${interval}s)…`)
          continue
        }
        setStatus(result.message)
        break
      }
    } catch (error) {
      setStatus(error instanceof Error ? error.message : String(error))
    } finally {
      if (!cancelledRef.current) {
        setBusy(false)
      }
    }
  }

  async function openLocalPacket(): Promise<void> {
    const picked = await pickPacket()
    if (picked === null) {
      return
    }
    await openPacket(picked.packet, picked.relpath, null)
    setMessage(strings.login.localLoaded)
    router.replace('/editor')
  }

  return (
    <View style={styles.root}>
      <AppBar title={strings.login.title} insetTop />
      <ScrollView contentContainerStyle={styles.content}>
        {message !== null ? (
          <Typography color="error">{message}</Typography>
        ) : null}
        <Typography variant="titleMedium">{strings.login.deviceFlowTitle}</Typography>
        {!deviceFlowEnabled ? (
          <Typography>{strings.login.deviceFlowDisabled}</Typography>
        ) : (
          <>
            <Button
              onPress={() => void startDeviceFlow()}
              disabled={busy || device !== null}
              accessibilityLabel="Masuk dengan GitHub"
            >
              Masuk dengan GitHub
            </Button>
            {device !== null ? (
              <>
                <Typography>{`URL: ${device.verificationUri}`}</Typography>
                <Typography>{`Kode: ${device.userCode}`}</Typography>
                <Button
                  variant="text"
                  onPress={() => {
                    void Clipboard.setStringAsync(device.userCode)
                    setStatus(strings.login.codeCopied)
                  }}
                  accessibilityLabel={strings.login.copyCode}
                >
                  {strings.login.copyCode}
                </Button>
              </>
            ) : null}
          </>
        )}
        {status.length > 0 ? <Typography>{status}</Typography> : null}

        <Typography variant="titleMedium">{strings.login.manualTokenTitle}</Typography>
        <Typography>{strings.login.manualTokenHelp}</Typography>
        <TextField
          label={strings.login.tokenLabel}
          value={manualToken}
          onChangeText={setManualToken}
          secureTextEntry
          accessibilityLabel={strings.login.tokenLabel}
          style={styles.field}
        />
        <Button
          onPress={() => void loginWithToken(manualToken)}
          disabled={manualToken.trim().length === 0}
          accessibilityLabel={strings.login.saveToken}
        >
          {strings.login.saveToken}
        </Button>

        <Button
          variant="outlined"
          onPress={() => void openLocalPacket()}
          accessibilityLabel={strings.login.openLocal}
        >
          {strings.login.openLocal}
        </Button>
      </ScrollView>
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  content: { padding: 16, gap: 12 },
  field: { width: '100%' },
})
