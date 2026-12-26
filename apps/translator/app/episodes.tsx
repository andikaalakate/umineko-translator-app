import { useRouter } from 'expo-router'
import { useEffect, useMemo } from 'react'
import { FlatList, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Button } from '@rootnative/components/button'
import { Card, CardContent } from '@rootnative/components/card'
import { LinearProgress } from '@rootnative/components/progress'
import { Typography } from '@rootnative/components/typography'
import type { TasksEntry } from '../src/domain/models'
import { useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'

interface EpisodeGroup {
  episode: string
  entries: TasksEntry[]
  done: number
  proses: number
  belum: number
}

export default function EpisodesScreen() {
  const router = useRouter()
  const tasks = useAppStore((state) => state.tasks)
  const loading = useAppStore((state) => state.loading)
  const message = useAppStore((state) => state.message)
  const loadTasks = useAppStore((state) => state.loadTasks)

  useEffect(() => {
    if (tasks.length === 0) {
      void loadTasks()
    }
  }, [tasks.length, loadTasks])

  const groups = useMemo<EpisodeGroup[]>(() => {
    const byEpisode = new Map<string, TasksEntry[]>()
    for (const entry of tasks) {
      const list = byEpisode.get(entry.episode) ?? []
      list.push(entry)
      byEpisode.set(entry.episode, list)
    }
    return [...byEpisode.entries()]
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([episode, entries]) => {
        const done = entries.filter((entry) => entry.status === 'done').length
        const proses = entries.filter((entry) => entry.status === 'proses').length
        return { episode, entries, done, proses, belum: entries.length - done - proses }
      })
  }, [tasks])

  return (
    <View style={styles.root}>
      <AppBar
        title={strings.episodes.title}
        insetTop
        actions={[
          {
            label: strings.episodes.settings,
            accessibilityLabel: strings.episodes.settings,
            onPress: () => router.push('/settings'),
          },
        ]}
      />
      {loading ? <LinearProgress /> : null}
      {message !== null ? (
        <Typography color="error" style={styles.message}>
          {message}
        </Typography>
      ) : null}
      {tasks.length === 0 && !loading ? (
        <View style={styles.empty}>
          <Typography>{strings.episodes.empty}</Typography>
          <Button onPress={() => void loadTasks()} accessibilityLabel={strings.episodes.loadTasks}>
            {strings.episodes.loadTasks}
          </Button>
        </View>
      ) : (
        <FlatList<EpisodeGroup>
          data={groups}
          keyExtractor={(group) => group.episode}
          contentContainerStyle={styles.list}
          renderItem={({ item }) => (
            <Card
              onPress={() =>
                router.push({ pathname: '/files', params: { episode: item.episode } })
              }
              accessibilityLabel={item.episode}
            >
              <CardContent>
                <Typography variant="titleMedium">{item.episode}</Typography>
                <Typography>
                  {`done ${item.done} · proses ${item.proses} · belum ${item.belum} · total ${item.entries.length}`}
                </Typography>
                <LinearProgress
                  progress={item.entries.length === 0 ? 0 : item.done / item.entries.length}
                />
              </CardContent>
            </Card>
          )}
        />
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  message: { padding: 12 },
  empty: { padding: 16, gap: 12 },
  list: { padding: 8, gap: 8 },
})
