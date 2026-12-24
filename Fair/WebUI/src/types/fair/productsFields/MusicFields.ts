import { AgeRating, Credit, Description, Distributive, Metadata, Party, Track } from "./common"

export interface MusicVolume {
  title: string
  number?: number // position in the product, if there are several albums
  total?: number // tracks on the album, if not all of them are described
  cover?: string // file id
  tracks: Track[]
}

export interface MusicFields {
  metadata: Metadata
  uri?: string
  descriptionMinimal: Description[]
  descriptionMaximal: Description[]
  licenseType: string
  licensingDetailsUrl?: string
  officialReleaseDate?: Date
  price?: string
  type?: string // Album, EP, Single, Track, Collection, Compilation, Soundtrack, Live
  artists?: Party[]
  credits?: Credit[]
  labels?: Party[]
  catalogNumber?: string
  barcode?: string // UPC or EAN
  albumNumber?: number
  formats?: string[] // FLAC 24/96, MP3 320 kbps
  genres?: string[]
  ageRatings?: AgeRating[]
  originalLanguage?: string
  originalCover?: string // file id
  art?: {
    screenshots: string[] // file ids
    videos?: string[]
  }
  volumes?: MusicVolume[]
  distributives?: Distributive[]
}
