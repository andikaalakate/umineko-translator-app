import { useRouter } from 'expo-router'
import { useMemo, useState } from 'react'
import { FlatList, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Button } from '@rootnative/components/button'
import { LinearProgress } from '@rootnative/components/progress'
import { Typography } from '@rootnative/components/typography'
import { ports, useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'
import { saveText } from '../src/platform/saveText'

export default function ReviewScreen() {
  const router = useRouter()
  const packet = useAppStore((state) => state.packet)
  const packetRelpath = useAppStore((state) => state.packetRelpath)
  const results = useAppStore((state) => state.results)
  const loading = useAppStore((state) => state.loading)
  const setLoading = useAppStore((state) => state.setLoading)
  const setMessage = useAppStore((state) => state.setMessage)
  const resultJson = useAppStore((state) => state.resultJson)
  const draftPathFor = useAppStore((state) => state.draftPathFor)
  const taskEntry = useAppStore((state) => state.taskEntry)
  const errors = useAppStore((state) => state.errors())

  const [pushStatus, setPushStatus] = useState('')
  const [pushed, setPushed] = useState(false)
  const [validations, setValidations] = useState(0)

  const itemCount = packet?.items.length ?? 0

  const summary = useMemo(
    () =>
      packet === null
        ? ''
        : `Chunk ${packet.meta.chunk_index}/${packet.meta.total_chunks} · ${packet.items.length} item · ${errors.length} error`,
    [errors.length, packet],
  )

  if (packet === null) {
    return (
      <View style={styles.root}>
        <Typography style={styles.message}>{strings.review.noPacket}</Typography>
      </View>
    )
  }

  async function exportResult(): Promise<void> {
    await saveText(`hasil_chunk_${packet?.meta.chunk_index ?? 0}.json`, resultJson())
    setPushStatus(strings.review.exportDone)
  }

  async function saveProject(): Promise<void> {
    const text = ports.projectStore.projectToJson({
      version: 1,
      packet_relpath: packetRelpath,
      results,
      saved_at: '',
    })
    await saveText('proyek.utproj', text)
    setPushStatus(strings.review.projectSaved)
  }

  async function push(): Promise<void> {
    const currentPacket = packet
    if (currentPacket === null) {
      return
    }
    const stem = (packetRelpath.split('/').pop() ?? '').replace(/\.json$/, '')
    const translator =
      taskEntry !== null && taskEntry.translator.trim().length > 0
        ? taskEntry.translator
        : 'tim'
    const episode = currentPacket.meta.episode
    const path = draftPathFor(packetRelpath)
    const message = `translate(${episode}/${stem} chunk ${currentPacket.meta.chunk_index}): ${translator}`
    setPushStatus(strings.review.pushing(path))
    setLoading(true)
    try {
      await ports.github.pushChunkResult(path, resultJson(), message)
      setPushed(true)
      setPushStatus(strings.review.pushDone(path))
    } catch (error) {
      const text = error instanceof Error ? error.message : String(error)
      setPushStatus(text)
      setMessage(text)
    } finally {
      setLoading(false)
    }
  }

  return (
    <View style={styles.root}>
      <AppBar
        title={strings.review.title}
        insetTop
        canGoBack
        onBackPress={() => router.back()}
      />
      <View style={styles.content}>
        {loading ? <LinearProgress /> : null}
        <Typography>
          {summary}
          {validations > 0 ? ` · validasi ulang #${validations}` : ''}
        </Typography>
        <Typography>
          {`${itemCount} item`}
        </Typography>
        {errors.length === 0 ? (
          <Typography color="primary">{strings.review.validOk}</Typography>
        ) : null}
        <FlatList<string>
          data={errors}
          keyExtractor={(errorText, idx) => `${idx}-${errorText}`}
          style={styles.errors}
          renderItem={({ item }) => (
            <Typography color="error">{item}</Typography>
          )}
        />
        <Button
          variant="outlined"
          onPress={() => setValidations((value) => value + 1)}
          accessibilityLabel={strings.review.revalidate}
        >
          {strings.review.revalidate}
        </Button>
        <Button
          variant="outlined"
          onPress={() => void exportResult()}
          accessibilityLabel={strings.review.exportJson}
        >
          {strings.review.exportJson}
        </Button>
        <Button
          variant="outlined"
          onPress={() => void saveProject()}
          accessibilityLabel={strings.review.saveProject}
        >
          {strings.review.saveProject}
        </Button>
        <Button
          onPress={() => void push()}
          disabled={errors.length > 0 || loading}
          accessibilityLabel={strings.review.push}
        >
          {pushed ? strings.review.pushed : strings.review.push}
        </Button>
        {errors.length > 0 ? (
          <Typography>{strings.review.pushBlocked(errors.length)}</Typography>
        ) : null}
        {pushStatus.length > 0 ? <Typography>{pushStatus}</Typography> : null}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  message: { padding: 16 },
  content: { flex: 1, padding: 16, gap: 12 },
  errors: { flex: 1 },
})
