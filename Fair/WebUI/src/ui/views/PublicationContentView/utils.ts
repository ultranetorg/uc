import { ComponentType } from "react"

import { ProductType } from "types"

import {
  DefaultPublicationContent,
  BookPublicationContent,
  GamePublicationContent,
  MusicPublicationContent,
  SoftwarePublicationContent,
  VideoPublicationContent,
} from "./content"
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
