import { Description } from "./Description"
import { GameAgeRating } from "./GameFields"
import { Source } from "./Release"

export type VideoPoster = {
  language: string
  id: string
}

export type VideoEpisode = {
  season?: number
  number: number
  originalTitle?: string
  titles: Description[]
  descriptions: Description[]
  duration?: number
  releaseDate?: number
  stillId?: string
}

export type VideoStream = {
  resolution?: string
  codec?: string
}

export type VideoAudio = {
  type?: string
  language: string
  author?: string
  format?: string
}

export type VideoSubtitle = {
  type?: string
  language: string
  author?: string
}

export type VideoRelease = {
  name: string
  season?: number
  number: number
  date?: number
  duration?: number
  video?: VideoStream
  audios: VideoAudio[]
  subtitles: VideoSubtitle[]
  sources: Source[]
}

/** An episode with the releases available for it; there is no episode data if only a release mentions it */
export type VideoEpisodeEntry = {
  season?: number
  number: number
  episode?: VideoEpisode
  releases: VideoRelease[]
}

export type VideoSeason = {
  key: string
  number?: number
  entries: VideoEpisodeEntry[]
}

export type VideoFields = {
  type?: string
  descriptions: Description[]
  releaseDate?: number
  originalLanguage?: string
  countries: string[]
  genres: string[]
  duration?: number
  ageRatings: GameAgeRating[]
  originalPosterId?: string
  posters: VideoPoster[]
}
