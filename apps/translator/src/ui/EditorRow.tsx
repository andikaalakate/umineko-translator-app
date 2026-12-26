import { Pressable, StyleSheet, View } from 'react-native'
import { Card, CardContent } from '@rootnative/components/card'
import { TextField } from '@rootnative/components/text-field'
import { Typography } from '@rootnative/components/typography'
import { isNonTranslatable, type PacketItem } from '../domain/models'
import { useAppStore } from '../state/appStore'
import { strings } from '../strings'

interface EditorRowProps {
  item: PacketItem
  displayName: string
  voice: string
  lineErrors: string[]
}

export function EditorRow({ item, displayName, voice, lineErrors }: EditorRowProps) {
  const value = useAppStore((state) => state.results[item.line] ?? '')
  const setResult = useAppStore((state) => state.setResult)
  const readOnly = isNonTranslatable(item)

  return (
    <Card accessibilityLabel={`L${item.line}`}>
      <CardContent style={styles.content}>
        <Typography variant="labelLarge">
          {`L${item.line} · ${displayName} · ${item.classification}${voice.length > 0 ? ` · voice: ${voice.slice(0, 80)}` : ''}`}
        </Typography>
        <Typography>{`EN: ${item.en}`}</Typography>
        {item.jp.trim().length > 0 ? <Typography>{`JP: ${item.jp}`}</Typography> : null}
        {item.existing_idn.trim().length > 0 ? (
          <Typography>{`existing_idn: ${item.existing_idn}`}</Typography>
        ) : null}
        {item.tm_matches.length > 0 ? (
          <View style={styles.tm}>
            <Typography variant="labelMedium">{strings.editor.tmHint}</Typography>
            {item.tm_matches.map((match, idx) => (
              <Pressable
                key={`${item.line}-${idx}`}
                disabled={readOnly}
                accessibilityRole="button"
                accessibilityLabel={`Pakai saran TM ${idx + 1}`}
                onPress={() => {
                  if (!readOnly) {
                    setResult(item.line, match.translation)
                  }
                }}
              >
                <Typography>{`• [${match.confidence}] ${match.translation}`}</Typography>
              </Pressable>
            ))}
          </View>
        ) : null}
        {readOnly ? (
          <>
            <Typography color="onSurfaceVariant">
              {value.length > 0 ? value : strings.editor.readOnlyEmpty}
            </Typography>
            <Typography color="onSurfaceVariant">{strings.editor.readOnly}</Typography>
          </>
        ) : (
          <TextField
            label={strings.editor.idnLabel}
            value={value}
            onChangeText={(text) => setResult(item.line, text)}
            multiline
            accessibilityLabel={`${strings.editor.idnLabel} L${item.line}`}
          />
        )}
        {lineErrors.map((errorText) => (
          <Typography key={errorText} color="error">
            {errorText}
          </Typography>
        ))}
      </CardContent>
    </Card>
  )
}

const styles = StyleSheet.create({
  content: { gap: 8, padding: 12 },
  tm: { gap: 2 },
})
