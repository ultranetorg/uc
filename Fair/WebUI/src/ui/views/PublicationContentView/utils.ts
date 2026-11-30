import { ComponentType } from "react"

import { ProductDetails, ProductType, PublicationDetails } from "types"

import {
  DefaultPublicationContent,
  BookPublicationContent,
  GamePublicationContent,
  MusicPublicationContent,
  SoftwarePublicationContent,
  VideoPublicationContent,
} from "./content"
import { getGameTitle, getVideoTitle } from "./content/utils"
import { ContentProps } from "./types"

const publicationContentMap: Partial<Record<ProductType, ComponentType<ContentProps>>> = {
  book: BookPublicationContent,
  game: GamePublicationContent,
  movie: VideoPublicationContent,
  music: MusicPublicationContent,
  software: SoftwarePublicationContent,
}

export const getPublicationContentByType = (productType: ProductType): ComponentType<ContentProps> => {
  return publicationContentMap[productType] ?? DefaultPublicationContent
}

const getLocalizedTitle = ({ type, fields }: ProductDetails | PublicationDetails): string | undefined => {
  switch (type) {
    case "game":
      return getGameTitle(fields)
    case "movie":
      return getVideoTitle(fields)
    default:
      return undefined
  }
}

export const getPublicationTitle = (productOrPublication: ProductDetails | PublicationDetails): string | undefined =>
  getLocalizedTitle(productOrPublication) ?? productOrPublication.title
