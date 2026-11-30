import {
  FieldValue,
  Source,
  VideoAudio,
  VideoEpisode,
  VideoFields,
  VideoRelease,
  VideoStream,
  VideoSubtitle,
} from "types"
import { getValue, pickByBrowserLanguage } from "utils"

import { getAgeRatings, getLocalized, getNodes, getNumber, getTexts, toText } from "./fieldNodes"
import { getDownloadSourceByLink } from "./getReleases"
import { getDescriptions } from "./utils"

const bySeasonAndNumber = (a: { season?: number; number: number }, b: { season?: number; number: number }): number =>
  (a.season ?? 0) - (b.season ?? 0) || a.number - b.number

const getStream = (fields: FieldValue[]): VideoStream | undefined => {
  const children = getNodes(fields, "video")[0]?.children
  const stream = {
    resolution: toText(getValue(children, "resolution")),
    codec: toText(getValue(children, "codec")),
  }
  return stream.resolution || stream.codec ? stream : undefined
}

const getAudios = (fields: FieldValue[]): VideoAudio[] =>
  getNodes(fields, "audio").flatMap(x => {
    const children = x.children ?? []
    const language = toText(getValue(children, "language"))
    return language
      ? [
          {
            type: toText(getValue(children, "type")),
            language: language.toLocaleUpperCase(),
            author: toText(getValue(children, "author")),
            format: toText(getValue(children, "format")),
          },
        ]
      : []
  })

const getSubtitles = (fields: FieldValue[]): VideoSubtitle[] =>
  getNodes(fields, "subtitle").flatMap(x => {
    const children = x.children ?? []
    const language = toText(getValue(children, "language"))
    return language
      ? [
          {
            type: toText(getValue(children, "type")),
            language: language.toLocaleUpperCase(),
            author: toText(getValue(children, "author")),
          },
        ]
      : []
  })

const getSources = (fields: FieldValue[]): Source[] =>
  getTexts(fields, "distributive").flatMap(uri => {
    const source = getDownloadSourceByLink(uri)
    return source ? [{ uri, source }] : []
  })

export const getVideoTitle = (fields: FieldValue[] | undefined): string | undefined =>
  pickByBrowserLanguage(getLocalized(getNodes(fields, "title")))?.text

export const getVideoFields = (fields: FieldValue[]): VideoFields => ({
  type: toText(getValue(fields, "type")),
  descriptions: getDescriptions(fields) ?? [],
  releaseDate: getNumber(fields, "release-date"),
  originalLanguage: toText(getValue(fields, "original-language")),
  countries: getTexts(fields, "country"),
  genres: getTexts(fields, "genre"),
  duration: getNumber(fields, "duration"),
  ageRatings: getAgeRatings(fields),
  originalPosterId: toText(getValue(fields, "original-poster")),
  posters: getNodes(fields, "poster").flatMap(x => {
    const language = toText(getValue(x.children, "language"))
    const id = toText(getValue(x.children, "id"))
    return language && id ? [{ language: language.toLocaleUpperCase(), id }] : []
  }),
})

const primaryLanguage = (language: string): string => language.toLowerCase().split(/[-_]/)[0]

/** A poster with the lettering in the language of the browser, otherwise the original one */
export const getVideoPosterId = ({ posters, originalPosterId }: VideoFields): string | undefined =>
  posters.find(x => primaryLanguage(x.language) === primaryLanguage(navigator.language ?? ""))?.id ??
  originalPosterId ??
  posters[0]?.id

export const getVideoEpisodes = (fields: FieldValue[]): VideoEpisode[] =>
  getNodes(fields, "episode")
    .flatMap<VideoEpisode>(x => {
      const children = x.children ?? []
      const number = getNumber(children, "number")
      return number === undefined
        ? []
        : [
            {
              season: getNumber(children, "season"),
              number,
              originalTitle: toText(getValue(children, "original-title")),
              titles: getLocalized(getNodes(children, "title")),
              descriptions: getDescriptions(children) ?? [],
              duration: getNumber(children, "duration"),
              releaseDate: getNumber(children, "release-date"),
              stillId: toText(getValue(children, "still")),
            },
          ]
    })
    .sort(bySeasonAndNumber)

export const getVideoReleases = (fields: FieldValue[]): VideoRelease[] =>
  getNodes(fields, "release")
    .flatMap<VideoRelease>(x => {
      const name = toText(x.value)
      const children = x.children ?? []
      const number = getNumber(children, "number")
      return name && number !== undefined
        ? [
            {
              name,
              season: getNumber(children, "season"),
              number,
              date: getNumber(children, "date"),
              duration: getNumber(children, "duration"),
              video: getStream(children),
              audios: getAudios(children),
              subtitles: getSubtitles(children),
              sources: getSources(children),
            },
          ]
        : []
    })
    .sort(bySeasonAndNumber)
