import { uniq } from "lodash"

import { FieldValue, VideoAudio, VideoEpisode, VideoFields, VideoPoster, VideoRelease, VideoSubtitle } from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getDistributives } from "./getReleases"
import {
  getAgeRatings,
  getAllChildren,
  getChildren,
  getDescriptions,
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

const getEpisodes = (fields: FieldValue[]): VideoEpisode[] =>
  getAllChildren(fields, "episodes")
    .filter(x => nameEq(x.name, "episode"))
    .map(x => {
      const children = x.children ?? []

      return {
        season: getValue<number>(children, "season"),
        number: getValue<number>(children, "number"),
        date: parseDate(getValue(children, "date")),
        originalTitle: getText(children, "original-title"),
        titles: getDescriptions(children, "title"),
        descriptions: getDescriptions(children, "description-maximal"),
        still: getText(children, "still"),
        duration: getValue<number>(children, "duration"),
      }
    })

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
          season: getValue<number>(children, "season"),
          number: getValue<number>(children, "number"),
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
    type: getText(getChildren(fields, "type"), "value"),
    originalLanguage: getText(fields, "original-language")?.toUpperCase(),
    countries: uniq(getTexts(getAllChildren(fields, "country"), "value")),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "screenshot"), "id")),
      videos: videos.length ? videos : undefined,
    },
    genres: uniq(getTexts(getAllChildren(fields, "genre"), "value")),
    ageRatings: getAgeRatings(fields),
    duration: getValue<number>(fields, "duration"),
    originalPoster: getText(fields, "original-poster"),
    posters: getPosters(fields),
    episodes: getEpisodes(fields),
    releases: getVideoReleases(fields),
    studios: getParties(fields, "studio"),
  }
}
