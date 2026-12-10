import { FieldValue, Release } from "types"
import { formatSupportedPlatforms, getValue } from "utils"

type BookFields = {
  author?: string
  publisher?: string
  isbn?: string
  publicationDate?: string
  genre?: string
  about?: string
  coverId?: string
}

export const buildBookFields = (fields?: FieldValue[]): BookFields => {
  if (!fields?.length) return {}

  return {
    author: getValue(fields, "author"),
    publisher: getValue(fields, "publisher"),
    isbn: getValue(fields, "isbn"),
    publicationDate: getValue(fields, "publication-date"),
    genre: getValue(fields, "genre"),
    about: getValue(fields, "about"),
    coverId: getValue(fields, "cover-id"),
  }
}

type VideoFieldMap = {
  director?: string
  writer?: string
  stars?: string
  time?: string
  releaseDate?: string
  countries?: string
  genre?: string
  quality?: string
  translation?: string
  imdb?: string
  posterId?: string
  about?: string
}

export function buildVideoFields(fields: FieldValue[] | undefined): VideoFieldMap {
  if (!fields?.length) return {}

  return {
    director: getValue(fields, "director"),
    writer: getValue(fields, "writer"),
    stars: getValue(fields, "stars"),
    time: getValue(fields, "time"),
    releaseDate: getValue(fields, "release-date"),
    countries: getValue(fields, "countries"),
    genre: getValue(fields, "genre"),
    quality: getValue(fields, "quality"),
    translation: getValue(fields, "translation"),
    imdb: getValue(fields, "imdb"),
    posterId: getValue(fields, "cover-id"),
    about: getValue(fields, "about"),
  }
}

export const getSupportedPlatforms = (releases: Release[]): string => {
  const uniq = [...new Set(releases.map(release => release.name))]
  return formatSupportedPlatforms(uniq)
}
