import { uniq } from "lodash"

import { FieldValue, MusicFields, MusicVolume } from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getDistributives } from "./getReleases"
import { getTracks } from "./getTracks"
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

const getVolumes = (fields: FieldValue[]): MusicVolume[] | undefined => {
  const volumes = fields
    .filter(x => nameEq(x.name, "volume"))
    .flatMap<MusicVolume>(x => {
      const title = (x.value as string | undefined)?.trim()
      if (!title) return []

      const children = x.children ?? []

      return [
        {
          title,
          number: getValue<number>(children, "number"),
          total: getValue<number>(children, "total"),
          cover: getText(children, "cover"),
          tracks: getTracks(children),
        },
      ]
    })

  return volumes.length ? volumes : undefined
}

export const buildMusicFields = (fields: FieldValue[]): MusicFields => {
  const art = getAllChildren(fields, "art")
  const videos = uniq(getTexts(getAllChildren(art, "video"), "uri").map(ensureHttp))
  const formats = uniq(getTexts(getAllChildren(fields, "format"), "value"))
  const distributives = getDistributives(fields)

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
    albumNumber: getValue<number>(fields, "number"),
    formats: formats.length ? formats : undefined,
    genres: getGenres(fields),
    ageRatings: getAgeRatings(fields),
    originalLanguage: getText(fields, "original-language")?.toUpperCase(),
    originalCover: getText(fields, "original-cover"),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "image"), "id")),
      videos: videos.length ? videos : undefined,
    },
    volumes: getVolumes(fields),
    distributives: distributives.length ? distributives : undefined,
  }
}
