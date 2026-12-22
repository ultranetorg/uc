import { AgeRating, Credit, Description, Distributive, Metadata, Party } from "./common"

export interface MusicTrack {
  title: string
  disc?: number
  number?: number // position on the album (on the disc)
  duration?: number // seconds
  isrc?: string
  preview?: string // file id
  credits?: Credit[]
}

export interface MusicAlbum {
  title: string
  number?: number // position in the product, if there are several albums
  type?: string // Album, EP, Single, Live
  date?: Date
  total?: number // tracks on the album, if not all of them are described
  cover?: string // file id
  credits?: Credit[]
  tracks: MusicTrack[]
}

// One product is one release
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
  albumNumber?: string
  formats?: string[] // FLAC 24/96, MP3 320 kbps
  genres?: string[]
  ageRatings?: AgeRating[]
  originalLanguage?: string
  originalCover?: string // file id
  art?: {
    screenshots: string[] // file ids
    videos?: string[]
  }
  albums?: MusicAlbum[]
  distributives: Distributive[]
}
