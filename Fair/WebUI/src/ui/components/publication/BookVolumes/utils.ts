import { sumBy } from "lodash"

import { BookVolume } from "types"
import { pickByBrowserLanguage } from "utils"

// The original title goes first: it is used if there is no title in the browser language
export const getLocalizedTitle = (volume: BookVolume, originalLanguage?: string): string =>
  pickByBrowserLanguage([{ language: originalLanguage ?? "", text: volume.title }, ...volume.titles])?.text ??
  volume.title

// "Смотритель (The Keeper)"
export const formatBookTitle = (volume: BookVolume, originalLanguage?: string): string => {
  const title = getLocalizedTitle(volume, originalLanguage)
  return title === volume.title ? title : `${title} (${volume.title})`
}

// An audiobook either has the duration itself or consists of chapters
export const getVolumeDuration = (volume: BookVolume): number | undefined =>
  volume.duration ?? (sumBy(volume.chapters, x => x.duration ?? 0) || undefined)
