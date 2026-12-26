import { File, Paths } from 'expo-file-system'
import * as Sharing from 'expo-sharing'

export async function saveText(filename: string, text: string): Promise<void> {
  const dir = new File(Paths.cache, filename).parentDirectory
  await dir.create({ intermediates: true, overwrite: false })
  const file = new File(dir, filename)
  await file.write(text)
  if (await Sharing.isAvailableAsync()) {
    await Sharing.shareAsync(file.uri, {
      mimeType: 'application/json',
      dialogTitle: filename,
    })
  }
}
