import { uniq } from "lodash"

import { FieldValue, SoftwareFields } from "types"

import { ensureHttp, parseDate } from "../formatUtils"

import { getReleases } from "./getReleases"
import { getAllChildren, getChildren, getDescriptions, getText, getTexts, getUrl, getValue } from "./commonUtils"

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
