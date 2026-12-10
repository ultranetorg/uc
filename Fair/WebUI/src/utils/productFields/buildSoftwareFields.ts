import { compact, uniq } from "lodash"

import { FieldValue, SoftwareFields } from "types"

import { ensureHttp, parseDate } from "../formatUtils"
import { isValidUrl } from "../urlUtils"

import { getReleases } from "./getReleases"
import { getChildren, getDescriptions, getValue, nameEq } from "./productFieldsUtils"

const getText = (fields: FieldValue[] | undefined, name: string): string | undefined =>
  getValue(fields, name)?.trim() || undefined

const getUrl = (fields: FieldValue[], name: string): string | undefined => {
  const url = getText(fields, name)
  return url && isValidUrl(url) ? ensureHttp(url) : undefined
}

const getTexts = (fields: FieldValue[], name: string): string[] =>
  compact(fields.filter(x => nameEq(x.name, name)).map(x => (x.value as string | undefined)?.trim()))

const getAllChildren = (fields: FieldValue[], name: string): FieldValue[] =>
  fields.filter(x => nameEq(x.name, name)).flatMap(x => x.children ?? [])

export const buildSoftwareFields = (fields: FieldValue[]): SoftwareFields => {
  const art = getAllChildren(fields, "art")
  const uiLanguages = uniq(getTexts(getAllChildren(fields, "uilanguages"), "language").map(x => x.toUpperCase()))
  const videos = uniq(getTexts(getAllChildren(art, "video"), "uri").map(ensureHttp))

  return {
    metadata: { version: getText(getChildren(fields, "metadata"), "version") ?? "" },
    uri: getUrl(fields, "uri") ?? "",
    tags: getText(fields, "tags"),
    uiLanguages: uiLanguages.length ? uiLanguages : undefined,
    descriptionMinimal: getDescriptions(fields, "description-minimal"),
    descriptionMaximal: getDescriptions(fields, "description-maximal"),
    logo: getText(fields, "logo") ?? "",
    licenseType: getText(fields, "license-type") ?? "",
    licensingDetailsUrl: getUrl(fields, "licensing-details-url"),
    eula: getText(fields, "eula") ?? "",
    price: getText(fields, "price"),
    art: {
      screenshots: uniq(getTexts(getAllChildren(art, "screenshot"), "id")),
      videos: videos.length ? videos : undefined,
    },
    officialReleaseDate: parseDate(getValue(fields, "official-release-date")),
    releases: getReleases(fields),
  }
}
