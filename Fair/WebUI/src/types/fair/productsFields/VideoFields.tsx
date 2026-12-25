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

export type VideoReleaseSeason = {
  number: number
  episodes: number[] // empty: the whole season
}

export type VideoRelease = {
  name: string
  seasons: VideoReleaseSeason[] // empty: a movie or a whole series
  date?: Date
  resolution?: string
  codec?: string
  audio: VideoAudio[]
  subtitles: VideoSubtitle[]
  distributives: Distributive[]
}

export type VideoMovie = {
  originalTitle?: string
  titles: Description[]
  descriptions: Description[]
}

export type VideoEpisode = VideoMovie & {
  season?: number
  seasonTitle?: string // in the original language
  seasonTotal?: number // episodes in the season, including the ones not described
  number?: number
  date?: Date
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
  totalSeasons?: number // including the ones not described
  episodes: VideoEpisode[] // of all the seasons
  movie?: VideoMovie // instead of episodes, if not a series
  releases?: VideoRelease[]
  credits?: Credit[]
}
