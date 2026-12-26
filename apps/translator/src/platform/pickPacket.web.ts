import { parsePacket, type Packet } from '../domain/models'

export interface PickedPacket {
  packet: Packet
  relpath: string
}

export function pickPacket(): Promise<PickedPacket | null> {
  return new Promise((resolve) => {
    const input = document.createElement('input')
    input.type = 'file'
    input.accept = '.json,application/json,text/plain'
    input.onchange = () => {
      const file = input.files?.[0]
      if (!file) {
        resolve(null)
        return
      }
      const reader = new FileReader()
      reader.onload = () => {
        try {
          const text = String(reader.result ?? '')
          const packet = parsePacket(JSON.parse(text) as unknown)
          resolve({ packet, relpath: `local/${file.name}` })
        } catch {
          resolve(null)
        }
      }
      reader.onerror = () => resolve(null)
      reader.readAsText(file)
    }
    input.click()
  })
}
