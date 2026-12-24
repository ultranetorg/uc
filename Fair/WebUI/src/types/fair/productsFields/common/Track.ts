import { Credit } from "./Credit"

export interface Track {
  title: string
  number?: number // position on the album or in the audiobook
  duration?: number // seconds
  isrc?: string
  credits?: Credit[]
}
