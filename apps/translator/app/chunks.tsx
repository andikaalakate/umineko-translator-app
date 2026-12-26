import { useLocalSearchParams, useRouter } from 'expo-router'
import { useEffect, useMemo, useState } from 'react'
import { FlatList, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Card, CardContent } from '@rootnative/components/card'
import { LinearProgress } from '@rootnative/components/progress'
import { Typography } from '@rootnative/components/typography'
import type { PacketIndex } from '../src/domain/models'
import { ports, useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'

function stemOf(filePath: string): string {
  const name = filePath.split('/').pop() ?? filePath
  return name.endsWith('.txt') ? name.slice(0, name.length - 4) : name
}

export function toRepoRelpath(packetPath: string, episode: string, stem: string): string {
  const marker = 'translation/packets/'
  const at = packetPath.indexOf(marker)
  if (at >= 0) {
    return packetPath.slice(at)
  }
  const name = packetPath.split(/[\\/]/).pop() ?? packetPath
  return episode === 'script'
    ? `translation/packets/script/${name}`
    : `translation/packets/${episode}/${name}`
}

export default function ChunksScreen() {
  const router = useRouter()
  const params = useLocalSearchParams<{ episode?: string; file?: string }>()
  const episode = params.episode ?? ''
  const filePath = params.file ?? ''
  const stem = useMemo(() => stemOf(filePath), [filePath])
  const loading = useAppStore((state) => state.loading)
  const setLoading = useAppStore((state) => state.setLoading)
  const openPacketByPath = useAppStore((state) => state.openPacketByPath)
  const tasks = useAppStore((state) => state.tasks)

  const [index, setIndex] = useState<PacketIndex | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [draftCounts, setDraftCounts] = useState<Record<string, number | null>>({})

  const indexPath =
    episode === 'script'
      ? `translation/packets/script/${stem}_index.json`
      : `translation/packets/${episode}/${stem}_index.json`
  const task = tasks.find((entry) => entry.file === filePath) ?? null

  useEffect(() => {
    let cancelled = false
    setLoading(true)
    ports.github
      .getPacketIndex(indexPath)
      .then(async (loaded) => {
        if (cancelled) return
        setIndex(loaded)
        const counts: Record<string, number | null> = {}
        await Promise.all(
          loaded.packets.map(async (packetPath) => {
            const rel = toRepoRelpath(packetPath, episode, stem)
            const draft = await ports.projectStore.loadDraft(rel)
            counts[rel] = draft === null ? null : Object.keys(draft.results).length
          }),
        )
        if (!cancelled) {
          setDraftCounts(counts)
        }
      })
      .catch((caught: unknown) => {
        if (!cancelled) {
          setError(caught instanceof Error ? caught.message : String(caught))
        }
      })
      .finally(() => {
        if (!cancelled) {
          setLoading(false)
        }
      })
    return () => {
      cancelled = true
    }
  }, [episode, indexPath, setLoading, stem])

  return (
    <View style={styles.root}>
      <AppBar title={stem} insetTop canGoBack onBackPress={() => router.back()} />
      {loading ? <LinearProgress /> : null}
      {error !== null ? (
        <Typography color="error" style={styles.message}>
          {error}
        </Typography>
      ) : null}
      {index !== null ? (
        <>
          <Typography style={styles.message}>
            {strings.chunks.loaded(index.total_lines, index.chunks)}
          </Typography>
          <FlatList
            data={index.packets}
            keyExtractor={(packetPath) => packetPath}
            contentContainerStyle={styles.list}
            renderItem={({ item: packetPath }) => {
              const rel = toRepoRelpath(packetPath, episode, stem)
              const label = rel.split('/').pop() ?? rel
              const draftCount = draftCounts[rel]
              return (
                <Card
                  onPress={() => {
                    void openPacketByPath(rel, task).then(() => router.push('/editor'))
                  }}
                  accessibilityLabel={label}
                >
                  <CardContent>
                    <Typography>{label}</Typography>
                    <Typography color="onSurfaceVariant">
                      {draftCount === null || draftCount === undefined
                        ? strings.chunks.draftMissing
                        : strings.chunks.draftSaved(draftCount)}
                    </Typography>
                  </CardContent>
                </Card>
              )
            }}
          />
        </>
      ) : null}
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  message: { padding: 12 },
  list: { padding: 8, gap: 8 },
})
