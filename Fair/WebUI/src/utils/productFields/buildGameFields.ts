import { uniq } from "lodash"

import { AgeRating, Developer, FieldValue, GameFields } from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getReleases } from "./getReleases"
import {
  getAllChildren,
  getChildren,
  getDescriptions,
  getText,
  getTexts,
  getUrl,
  getValue,
  nameEq,
} from "./commonUtils"

const getLanguages = (fields: FieldValue[], name: string): string[] =>
  uniq(getTexts(fields, name).map(x => x.toUpperCase()))

const getLocalization = (fields: FieldValue[]): GameFields["localization"] => {
  const localization = getAllChildren(fields, "localization")
  const interfaceLanguages = getLanguages(localization, "interface")
  if (!interfaceLanguages.length) return undefined

  const audio = getLanguages(localization, "audio")
  const subtitle = getLanguages(localization, "subtitle")

  return {
    interface: interfaceLanguages,
    audio: audio.length ? audio : undefined,
    subtitle: subtitle.length ? subtitle : undefined,
  }
}

const getAgeRatings = (fields: FieldValue[]): AgeRating[] | undefined => {
  const ageRatings = fields
    .filter(x => nameEq(x.name, "age-rating"))
    .flatMap<AgeRating>(x => {
      const authority = getText(x.children, "authority")
      const value = getText(x.children, "value")
      return authority && value ? [{ authority, value }] : []
    })

  return ageRatings.length ? ageRatings : undefined
}

const getDevelopers = (fields: FieldValue[]): Developer[] =>
  fields
    .filter(x => nameEq(x.name, "developer"))
    .flatMap<Developer>(x => {
      const children = x.children ?? []
      const name = getText(children, "name")
      return name ? [{ name, uri: getUrl(children, "uri") }] : []
    })

export const buildGameFields = (fields: FieldValue[]): GameFields => {
  const art = getAllChildren(fields, "art")
  const videos = uniq(getTexts(getAllChildren(art, "video"), "uri").map(ensureHttp))

  return {
    metadata: { version: getText(getChildren(fields, "metadata"), "version") ?? "" },
    uri: getUrl(fields, "uri") ?? "",
    descriptionMinimal: getDescriptions(fields, "description-minimal"),
    descriptionMaximal: getDescriptions(fields, "description-maximal"),
    licenseType: getText(fields, "license-type") ?? "",
    licensingDetailsUrl: getUrl(fields, "licensing-details-url"),
    eula: getText(fields, "eula") ?? "",
    officialReleaseDate: parseDate(getValue(fields, "official-release-date")),
    price: getText(fields, "price"),
    logo: getText(fields, "logo") ?? "",
    cover: getText(fields, "cover"),
    genres: uniq(getTexts(getAllChildren(fields, "genre"), "value")),
    modes: uniq(getTexts(getAllChildren(fields, "mode"), "value")),
    inputs: uniq(getTexts(getAllChildren(fields, "input"), "value")),
    localization: getLocalization(fields),
    ageRatings: getAgeRatings(fields),
    developers: getDevelopers(fields),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "screenshot"), "id")),
      videos: videos.length ? videos : undefined,
    },
    releases: getReleases(fields),
  }
}
