import { AgeRating, Description, Developer, Localization, Metadata, Release } from "./common"

export type GameFields = {
  metadata: Metadata
  uri: string
  descriptionMinimal: Description[]
  descriptionMaximal: Description[]
  licenseType: string
  licensingDetailsUrl?: string
  eula: string
  officialReleaseDate?: Date
  price?: string
  logo: string // file id
  cover?: string // file id
  genres: string[]
  modes: string[] // Singleplayer, Multiplayer, Co-op, Split-screen, MMO
  inputs: string[] // Keyboard+Mouse, Gamepad, Touch, VR
  localization?: Localization
  ageRatings?: AgeRating[]
  developers: Developer[]
  art: {
    screenshots: string[] // file ids
    videos?: string[]
  }
  releases?: Release[]
}
