import { sortBy, uniq } from "lodash"

import {
  FieldValue,
  VideoAudio,
  VideoEpisode,
  VideoFields,
  VideoMovie,
  VideoPoster,
  VideoRelease,
  VideoReleaseSeason,
  VideoSubtitle,
} from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getDistributives } from "./getReleases"
import {
  getAgeRatings,
  getAllChildren,
  getChildren,
  getCountries,
  getCredits,
  getDescriptions,
  getGenres,
  getParties,
  getText,
  getTexts,
  getUrl,
  getValue,
  nameEq,
} from "./commonUtils"

const getPosters = (fields: FieldValue[]): VideoPoster[] =>
  fields
    .filter(x => nameEq(x.name, "poster"))
    .flatMap<VideoPoster>(x => {
      const children = x.children ?? []
      const id = getText(children, "id")
      return id ? [{ countries: uniq(getTexts(children, "country")), id }] : []
    })

// The value of a movie, a season or an episode is its title in the original language
const getOriginalTitle = (field: FieldValue): string | undefined =>
  (field.value as string | undefined)?.trim() || undefined

const getMovie = (fields: FieldValue[]): VideoMovie | undefined => {
  const video = fields.find(x => nameEq(x.name, "video"))
  if (!video) return undefined

  const children = video.children ?? []

  return {
    originalTitle: getOriginalTitle(video),
    titles: getDescriptions(children, "title"),
    descriptions: getDescriptions(children, "description-maximal"),
  }
}

const getEpisodes = (fields: FieldValue[]): VideoEpisode[] =>
  fields
    .filter(x => nameEq(x.name, "season"))
    .flatMap(season => {
      const seasonChildren = season.children ?? []

      return seasonChildren
        .filter(x => nameEq(x.name, "episode"))
        .map(x => {
          const children = x.children ?? []

          return {
            season: getValue<number>(seasonChildren, "number"),
            seasonTitle: getOriginalTitle(season),
            seasonTotal: getValue<number>(seasonChildren, "total"),
            number: getValue<number>(children, "number"),
            date: parseDate(getValue(children, "date")),
            originalTitle: getOriginalTitle(x),
            titles: getDescriptions(children, "title"),
            descriptions: getDescriptions(children, "description-maximal"),
            still: getText(children, "still"),
            duration: getValue<number>(children, "duration"),
            credits: getCredits(children),
          }
        })
    })

const getNumericFields = (fields: FieldValue[], name: string): FieldValue[] =>
  fields.filter(x => nameEq(x.name, name) && typeof x.value === "number")

const getAudio = (fields: FieldValue[]): VideoAudio[] =>
  fields
    .filter(x => nameEq(x.name, "audio"))
    .map(x => ({
      type: getText(x.children, "type"),
      language: getText(x.children, "language")?.toUpperCase(),
      author: getText(x.children, "author"),
      format: getText(x.children, "format"),
    }))

const getSubtitles = (fields: FieldValue[]): VideoSubtitle[] =>
  fields
    .filter(x => nameEq(x.name, "subtitle"))
    .map(x => ({
      type: getText(x.children, "type"),
      language: getText(x.children, "language")?.toUpperCase(),
      author: getText(x.children, "author"),
    }))

const getReleaseSeasons = (fields: FieldValue[]): VideoReleaseSeason[] => {
  const seasons = getNumericFields(fields, "season").map(x => ({
    number: x.value as number,
    episodes: sortBy(uniq(getNumericFields(x.children ?? [], "episode").map(e => e.value as number))),
  }))
  return sortBy(seasons, x => x.number)
}

const getVideoReleases = (fields: FieldValue[]): VideoRelease[] | undefined => {
  const releases = fields
    .filter(x => nameEq(x.name, "release"))
    .flatMap<VideoRelease>(x => {
      const name = x.value as string
      if (!name) return []

      const children = x.children ?? []

      const distributives = getDistributives(children) ?? []

      const video = getChildren(children, "video")

      return [
        {
          name,
          seasons: getReleaseSeasons(children),
          date: parseDate(getValue(children, "date")),
          resolution: getText(video, "resolution"),
          codec: getText(video, "codec"),
          audio: getAudio(children),
          subtitles: getSubtitles(children),
          distributives,
        },
      ]
    })

  return releases.length ? releases : undefined
}

export const buildVideoFields = (fields: FieldValue[]): VideoFields => {
  const art = getAllChildren(fields, "art")
  const videos = uniq(getTexts(getAllChildren(art, "video"), "uri").map(ensureHttp))

  return {
    metadata: { version: getText(getChildren(fields, "metadata"), "version") ?? "" },
    uri: getUrl(fields, "uri"),
    descriptionMinimal: getDescriptions(fields, "description-minimal"),
    descriptionMaximal: getDescriptions(fields, "description-maximal"),
    licenseType: getText(fields, "license-type") ?? "",
    licensingDetailsUrl: getUrl(fields, "licensing-details-url"),
    officialReleaseDate: parseDate(getValue(fields, "official-release-date")),
    price: getText(fields, "price"),
    type: getText(fields, "type"),
    originalLanguage: getText(fields, "original-language")?.toUpperCase(),
    countries: getCountries(fields),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "image"), "id")),
      videos: videos.length ? videos : undefined,
    },
    genres: getGenres(fields),
    ageRatings: getAgeRatings(fields),
    duration: getValue<number>(fields, "duration"),
    originalPoster: getText(fields, "original-poster"),
    posters: getPosters(fields),
    totalSeasons: getValue<number>(fields, "total"),
    episodes: getEpisodes(fields),
    movie: getMovie(fields),
    releases: getVideoReleases(fields),
    studios: getParties(fields, "studio"),
    credits: getCredits(fields),
  }
}
