import { useRouter } from 'expo-router'
import { useMemo, useState } from 'react'
import { FlatList, StyleSheet, View } from 'react-native'
import { AppBar } from '@rootnative/components/appbar'
import { Button } from '@rootnative/components/button'
import { LinearProgress } from '@rootnative/components/progress'
import { Typography } from '@rootnative/components/typography'
import { validate } from '../src/domain/validator'
import { useAppStore } from '../src/state/appStore'
import { strings } from '../src/strings'
import { EditorRow } from '../src/ui/EditorRow'

export default function EditorScreen() {
  const router = useRouter()
  const packet = useAppStore((state) => state.packet)
  const results = useAppStore((state) => state.results)
  const loading = useAppStore((state) => state.loading)
  const [showContext, setShowContext] = useState(false)

  const errorsByLine = useMemo<Record<number, string[]>>(() => {
    if (packet === null) {
      return {}
    }
    const map = new Map<number, string>()
    for (const [key, value] of Object.entries(results)) {
      map.set(Number(key), value)
    }
    const grouped: Record<number, string[]> = {}
    for (const errorText of validate(packet, map)) {
      const match = /^L(\d+):/.exec(errorText)
      const line = match ? Number(match[1]) : -1
      const list = grouped[line] ?? []
      list.push(errorText)
      grouped[line] = list
    }
    return grouped
  }, [packet, results])

  const errorCount = useMemo(
    () => Object.values(errorsByLine).reduce((sum, list) => sum + list.length, 0),
    [errorsByLine],
  )

  if (packet === null) {
    return (
      <View style={styles.root}>
        <Typography style={styles.message}>{strings.editor.noPacket}</Typography>
      </View>
    )
  }

  return (
    <View style={styles.root}>
      <AppBar
        title={`${packet.meta.episode} · chunk ${packet.meta.chunk_index}/${packet.meta.total_chunks}`}
        insetTop
        canGoBack
        onBackPress={() => router.back()}
        actions={[
          {
            label: strings.editor.review,
            accessibilityLabel: strings.editor.review,
            onPress: () => router.push('/review'),
          },
        ]}
      />
      {loading ? <LinearProgress /> : null}
      <View style={styles.toolbar}>
        <Button
          variant="text"
          onPress={() => setShowContext((value) => !value)}
          accessibilityLabel={showContext ? strings.editor.hideContext : strings.editor.showContext}
        >
          {showContext ? strings.editor.hideContext : strings.editor.showContext}
        </Button>
        <Typography>{`Error: ${errorCount}`}</Typography>
      </View>
      {showContext ? (
        <View style={styles.context}>
          {packet.meta.prev_context.map((line) => (
            <Typography key={`prev-${line.line}`} color="onSurfaceVariant">
              {`‹ L${line.line} ${line.speaker_id}: ${line.en}`}
            </Typography>
          ))}
          {packet.meta.next_context.map((line) => (
            <Typography key={`next-${line.line}`} color="onSurfaceVariant">
              {`› L${line.line} ${line.speaker_id}: ${line.en}`}
            </Typography>
          ))}
        </View>
      ) : null}
      {packet.meta.matched_glossary.length > 0 ? (
        <View style={styles.context}>
          <Typography variant="labelLarge">{strings.editor.glossaryTitle}</Typography>
          {packet.meta.matched_glossary.map((hit) => (
            <Typography key={`${hit.source}-${hit.target}`}>
              {`• ${hit.source} → ${hit.target}${hit.category.length > 0 ? ` (${hit.category})` : ''}`}
            </Typography>
          ))}
        </View>
      ) : null}
      <FlatList
        data={packet.items}
        keyExtractor={(item) => String(item.line)}
        contentContainerStyle={styles.list}
        renderItem={({ item }) => {
          const speaker = packet.meta.speakers_in_chunk[item.speaker_id]
          return (
            <EditorRow
              item={item}
              displayName={speaker?.name ?? item.speaker_name}
              voice={speaker?.voice_profile ?? ''}
              lineErrors={errorsByLine[item.line] ?? []}
            />
          )
        }}
      />
    </View>
  )
}

const styles = StyleSheet.create({
  root: { flex: 1 },
  message: { padding: 16 },
  toolbar: { flexDirection: 'row', alignItems: 'center', padding: 8, gap: 8 },
  context: { paddingHorizontal: 12, gap: 2 },
  list: { padding: 8, gap: 8 },
})
