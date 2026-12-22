import { uniq } from "lodash"

import { FieldValue, MusicFields, MusicPart, MusicTrack } from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getDistributives } from "./getReleases"
import {
  getAgeRatings,
  getAllChildren,
  getChildren,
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

const getTracks = (fields: FieldValue[]): MusicTrack[] =>
  fields
    .filter(x => nameEq(x.name, "track"))
    .flatMap<MusicTrack>(x => {
      const title = (x.value as string | undefined)?.trim()
      if (!title) return []

      const children = x.children ?? []

      return [
        {
          title,
          number: getValue<number>(children, "number"),
          duration: getValue<number>(children, "duration"),
          isrc: getText(children, "isrc"),
          credits: getCredits(children),
        },
      ]
    })

const getParts = (fields: FieldValue[]): MusicPart[] | undefined => {
  const parts = fields
    .filter(x => nameEq(x.name, "part"))
    .flatMap<MusicPart>(x => {
      const title = (x.value as string | undefined)?.trim()
      if (!title) return []

      const children = x.children ?? []

      return [
        {
          title,
          number: getValue<number>(children, "number"),
          total: getValue<number>(children, "total"),
          cover: getText(children, "cover"),
          credits: getCredits(children),
          tracks: getTracks(children),
        },
      ]
    })

  return parts.length ? parts : undefined
}

export const buildMusicFields = (fields: FieldValue[]): MusicFields => {
  const art = getAllChildren(fields, "art")
  const videos = uniq(getTexts(getAllChildren(art, "video"), "uri").map(ensureHttp))
  const formats = uniq(getTexts(getAllChildren(fields, "format"), "value"))

  return {
    metadata: { version: getText(getChildren(fields, "metadata"), "version") ?? "" },
    uri: getUrl(fields, "uri") ?? "",
    descriptionMinimal: getDescriptions(fields, "description-minimal"),
    descriptionMaximal: getDescriptions(fields, "description-maximal"),
    licenseType: getText(fields, "license-type") ?? "",
    licensingDetailsUrl: getUrl(fields, "licensing-details-url"),
    officialReleaseDate: parseDate(getValue(fields, "official-release-date")),
    price: getText(fields, "price"),
    type: getText(fields, "type"),
    artists: getParties(fields, "artist"),
    credits: getCredits(fields),
    labels: getParties(fields, "label"),
    catalogNumber: getText(fields, "catalog-number"),
    barcode: getText(fields, "barcode"),
    albumNumber: getText(fields, "number"),
    formats: formats.length ? formats : undefined,
    genres: getGenres(fields),
    ageRatings: getAgeRatings(fields),
    originalLanguage: getText(fields, "original-language")?.toUpperCase(),
    originalCover: getText(fields, "original-cover"),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "image"), "id")),
      videos: videos.length ? videos : undefined,
    },
    parts: getParts(fields),
    distributives: getDistributives(fields),
  }
}
