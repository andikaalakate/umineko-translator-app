import { useLocalSearchParams, useRouter } from 'expo-router'
import { useMemo } from 'react'
import { FlatList, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Card, CardContent } from '@rootnative/components/card'
import { Typography } from '@rootnative/components/typography'
import { useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'

export default function FilesScreen() {
  const router = useRouter()
  const params = useLocalSearchParams<{ episode?: string }>()
  const episode = params.episode ?? ''
  const tasks = useAppStore((state) => state.tasks)

  const files = useMemo(
    () => tasks.filter((entry) => entry.episode === episode),
    [episode, tasks],
  )

  return (
    <View style={styles.root}>
      <AppBar
        title={`${strings.files.titlePrefix} ${episode}`}
        insetTop
        canGoBack
        onBackPress={() => router.back()}
      />
      <FlatList
        data={files}
        keyExtractor={(entry) => `${entry.episode}/${entry.file}`}
        contentContainerStyle={styles.list}
        renderItem={({ item }) => (
          <Card
            onPress={() =>
              router.push({
                pathname: '/chunks',
                params: { episode, file: item.file },
              })
            }
            accessibilityLabel={item.file}
          >
            <CardContent>
              <Typography>{item.file}</Typography>
              <Typography color="onSurfaceVariant">
                {`${item.chapter} — ${item.status}${item.translator.length > 0 ? ` — ${item.translator}` : ''}`}
              </Typography>
            </CardContent>
          </Card>
        )}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  list: { padding: 8, gap: 8 },
})
