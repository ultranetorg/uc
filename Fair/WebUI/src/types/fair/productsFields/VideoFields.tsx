import { AgeRating, Credit, Description, Distributive, Metadata, Party } from "./common"

export type VideoPoster = {
  countries: string[] // ISO 3166 codes
  id: string // file id
}

export type VideoAudio = {
  type?: string // Original, Dub, Voiceover, Commentary
  language?: string
  author?: string
  format?: string // AAC 2.0, AC3 5.1, DTS-HD MA 7.1
}

export type VideoSubtitle = {
  type?: string // Full, Forced, SDH
  language?: string
  author?: string
}

export type VideoRelease = {
  name: string
  season?: number // season and number: an episode; season only: a whole season; neither: a movie or a whole series
  number?: number
  date?: Date
  resolution?: string
  codec?: string
  audio: VideoAudio[]
  subtitles: VideoSubtitle[]
  distributives: Distributive[]
}

export type VideoEpisode = {
  season?: number
  number?: number
  date?: Date
  originalTitle?: string
  titles: Description[]
  descriptions: Description[]
  still?: string // file id
  duration?: number // seconds
  credits?: Credit[] // if differ from the credits of the product
}

export type VideoFields = {
  metadata: Metadata
  studios?: Party[]
  uri?: string
  descriptionMinimal: Description[]
  descriptionMaximal: Description[]
  licenseType: string
  licensingDetailsUrl?: string
  officialReleaseDate?: Date
  price?: string
  type?: string // Movie, Series, Miniseries, Short, Concert, Lecture, Clip
  originalLanguage?: string
  countries?: string[] // ISO 3166 codes
  art?: {
    screenshots: string[] // file ids
    videos?: string[]
  }
  genres?: string[]
  ageRatings?: AgeRating[]
  duration?: number // seconds
  originalPoster?: string // file id
  posters: VideoPoster[]
  episodes: VideoEpisode[]
  releases?: VideoRelease[]
  credits?: Credit[]
}
