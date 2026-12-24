import { AgeRating, Credit, Description, Distributive, Metadata, Party, Track } from "./common"

export interface BookSeries {
  title: string
  total: number // volumes in the series
}

// A single book, either a stand-alone one or a volume of the series
export interface BookVolume {
  title: string // in the original language
  number?: number // position in the series
  total?: number // chapters in the book, if not all of them are described
  titles: Description[] // localized titles
  isbn?: string
  cover?: string // file id
  descriptions: Description[]
  credits?: Credit[] // if differ from the credits of the product
  pages?: number
  duration?: number // seconds, for an audiobook without chapters
  chapters: Track[] // of an audiobook
}

export interface BookFields {
  metadata: Metadata
  uri?: string
  descriptionMinimal: Description[]
  descriptionMaximal: Description[]
  licenseType: string
  licensingDetailsUrl?: string
  price?: string
  type?: string // Book, Audiobook
  officialReleaseYear?: number // of the first publication, negative for BC
  authors?: Party[]
  publishers?: Party[]
  originalLanguage?: string
  genres?: string[]
  ageRatings?: AgeRating[]
  credits?: Credit[] // everyone but the authors: compilers, editors, narrators
  originalCover?: string // file id
  formats?: string[] // EPUB, PDF, M4B, MP3 128 kbps
  series?: BookSeries // absent for a stand-alone book
  volumes?: BookVolume[]
  distributives?: Distributive[]
}
