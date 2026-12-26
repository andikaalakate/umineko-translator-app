import * as DocumentPicker from 'expo-document-picker'
import { File } from 'expo-file-system'
import { parsePacket, type Packet } from '../domain/models'

export interface PickedPacket {
  packet: Packet
  relpath: string
}

export async function pickPacket(): Promise<PickedPacket | null> {
  const result = await DocumentPicker.getDocumentAsync({
    type: ['application/json', 'text/plain'],
    copyToCacheDirectory: true,
  })
  if (result.canceled || result.assets.length === 0) {
    return null
  }
  const asset = result.assets[0]
  if (!asset) {
    return null
  }
  const text = await new File(asset.uri).text()
  const packet = parsePacket(JSON.parse(text) as unknown)
  const name = asset.name.length > 0 ? asset.name : 'packet.json'
  return { packet, relpath: `local/${name}` }
}
