import { Description } from "./Description"
import { Distributive, Requirements } from "./Release"

export type GameParty = {
  name: string
  uri?: string
}

export type GameAgeRating = {
  authority: string
  value: string
}

export type GameLocalization = {
  interface: string[]
  audio: string[]
  subtitle: string[]
}

export type GameRelease = {
  name: string
  version?: string
  requirements: Requirements
  distributives: Distributive[]
}

export type GameFields = {
  descriptions: Description[]
  genres: string[]
  modes: string[]
  players?: number
  inputs: string[]
  localization?: GameLocalization
  ageRatings: GameAgeRating[]
  licenseType?: string
  licensingDetailsUrl?: string
  developers: GameParty[]
  coverId?: string
}
