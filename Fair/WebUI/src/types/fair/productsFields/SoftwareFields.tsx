import { Description, Metadata, Release } from "./common"

export type SoftwareFields = {
  metadata: Metadata
  uri?: string
  tags?: string
  uiLanguages?: string[]
  descriptionMinimal: Description[]
  descriptionMaximal: Description[]
  logo: string // file id
  licenseType: string
  licensingDetailsUrl?: string
  eula: string
  price?: string
  art?: {
    screenshots: string[] // file ids
    videos?: string[]
  }
  officialReleaseDate?: Date
  releases?: Release[]
}
