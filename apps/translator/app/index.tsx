import { Redirect } from 'expo-router'
import { useEffect } from 'react'
import { View } from 'react-native'
import { useAppStore } from '../src/state/appStore'

export default function IndexScreen() {
  const hydrated = useAppStore((state) => state.hydrated)
  const loggedIn = useAppStore((state) => state.loggedIn)
  const hydrate = useAppStore((state) => state.hydrate)

  useEffect(() => {
    void hydrate()
  }, [hydrate])

  if (!hydrated) {
    return <View />
  }

  return <Redirect href={loggedIn ? '/episodes' : '/login'} />
}
