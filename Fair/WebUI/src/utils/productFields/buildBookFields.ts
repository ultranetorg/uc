import { uniq } from "lodash"

import { BookFields, BookSeries, BookVolume, FieldValue } from "types"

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

const getSeries = (fields: FieldValue[]): BookSeries | undefined => {
  const title = getText(fields, "series")
  const total = getValue<number>(getChildren(fields, "series"), "total")
  return title && total !== undefined ? { title, total } : undefined
}

const getVolumes = (fields: FieldValue[]): BookVolume[] | undefined => {
  const volumes = fields
    .filter(x => nameEq(x.name, "volume"))
    .flatMap<BookVolume>(x => {
      const title = (x.value as string | undefined)?.trim()
      if (!title) return []

      const children = x.children ?? []

      return [
        {
          title,
          number: getValue<number>(children, "number"),
          total: getValue<number>(children, "total"),
          titles: getDescriptions(children, "title"),
          isbn: getText(children, "isbn"),
          cover: getText(children, "cover"),
          descriptions: getDescriptions(children, "description-maximal"),
          credits: getCredits(children),
          pages: getValue<number>(children, "pages"),
          duration: getValue<number>(children, "duration"),
          chapters: getTracks(children),
        },
      ]
    })

  return volumes.length ? volumes : undefined
}

export const buildBookFields = (fields: FieldValue[]): BookFields => {
  const formats = uniq(getTexts(getAllChildren(fields, "format"), "value"))
  const distributives = getDistributives(fields)

  return {
    metadata: { version: getText(getChildren(fields, "metadata"), "version") ?? "" },
    uri: getUrl(fields, "uri"),
    descriptionMinimal: getDescriptions(fields, "description-minimal"),
    descriptionMaximal: getDescriptions(fields, "description-maximal"),
    licenseType: getText(fields, "license-type") ?? "",
    licensingDetailsUrl: getUrl(fields, "licensing-details-url"),
    price: getText(fields, "price"),
    type: getText(fields, "type"),
    officialReleaseYear: getValue<number>(fields, "official-release-year"),
    authors: getParties(fields, "author"),
    publishers: getParties(fields, "publisher"),
    originalLanguage: getText(fields, "original-language")?.toUpperCase(),
    genres: getGenres(fields),
    ageRatings: getAgeRatings(fields),
    credits: getCredits(fields),
    originalCover: getText(fields, "original-cover"),
    formats: formats.length ? formats : undefined,
    series: getSeries(fields),
    volumes: getVolumes(fields),
    distributives: distributives.length ? distributives : undefined,
  }
}
