import { FieldValue } from "types"
import { getValue } from "utils"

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
