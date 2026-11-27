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
import { getGameTitle } from "./content/utils"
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

export const getPublicationTitle = (productOrPublication: ProductDetails | PublicationDetails): string | undefined =>
  (productOrPublication.type === "game" ? getGameTitle(productOrPublication.fields) : undefined) ??
  productOrPublication.title
