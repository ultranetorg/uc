import { TFunction } from "i18next"

import { BaseVotableOperation } from "types"

const OS_DIVIDER = " | "
const SOFTWARE_DELIMITER = ", "
const THREE_DOTS = "..."

export const formatAr = (t: TFunction, approved: number, rejected: number) =>
  `${t("common:approved")}: ${approved} / ${t("common:rejected")}: ${rejected}`

export const formatArShort = (approved: number, rejected: number) => `${approved} / ${rejected}`

export const formatDate = (seconds: number): string =>
  new Intl.DateTimeFormat(undefined).format(new Date(Date.UTC(2026, 0, 1) + seconds * 1000))

export const formatSupportedPlatforms = (platforms: string[]): string => platforms.join(" / ")

export const formatLanguageByBrowser = (language: string): string => {
  const locale = navigator.language
  try {
    const name = new Intl.DisplayNames(locale ? [locale, "en"] : ["en"], { type: "language" }).of(language)
    return name ? name.charAt(0).toLocaleUpperCase(locale || undefined) + name.slice(1) : language
  } catch {
    return language // not a language code
  }
}

export const formatUiLanguages = (languages: string[]): string => languages.map(formatLanguageByBrowser).join(", ")

export const formatDuration = (t: TFunction, durationInHours: number): string => {
  const HOURS_IN_DAY = 24
  const HOURS_IN_MONTH = 30 * HOURS_IN_DAY
  const HOURS_IN_YEAR = 365 * HOURS_IN_DAY

  if (durationInHours >= HOURS_IN_YEAR) {
    const years = Math.floor(durationInHours / HOURS_IN_YEAR)
    const months = Math.floor((durationInHours - years * HOURS_IN_YEAR) / HOURS_IN_MONTH)
    return months > 0
      ? t("date:year", { count: years }) + " " + t("date:month", { count: months })
      : t("date:year", { count: years })
  }

  if (durationInHours >= 31 * HOURS_IN_DAY) {
    const months = Math.floor(durationInHours / HOURS_IN_MONTH)
    const days = Math.floor((durationInHours - months * HOURS_IN_MONTH) / HOURS_IN_DAY)
    return days > 0
      ? t("date:month", { count: months }) + " " + t("date:day", { count: days })
      : t("date:month", { count: months })
  }

  if (durationInHours >= HOURS_IN_DAY) {
    const days = Math.floor(durationInHours / HOURS_IN_DAY)
    const hours = Math.floor(durationInHours - days * HOURS_IN_DAY)
    return hours > 0
      ? t("date:day", { count: days }) + " " + t("date:hour", { count: hours })
      : t("date:day", { count: days })
  }

  return t("date:hour", { count: Math.floor(durationInHours) })
}

export const formatOption = (option: BaseVotableOperation, t: TFunction) => {
  return t(`operations:${option.$type}`)
}

export const formatOSes = (oses: string[], maxItems: number = 3): string =>
  oses.length > maxItems ? oses.slice(0, maxItems).join(OS_DIVIDER) + " " + THREE_DOTS : oses.join(OS_DIVIDER)

export const formatPercents = (value?: number): string | undefined => (value !== undefined ? `${value} %` : undefined)

export const formatSoftwareCategories = (categories: string[]) => categories.join(SOFTWARE_DELIMITER)

export const formatTitle = (title: string, maxLength: number = 40, endLength: number = 16): string => {
  if (title.length <= maxLength) {
    return title
  }

  const availableStartLength = maxLength - endLength - THREE_DOTS.length // Minus "..."
  const start = title.slice(0, availableStartLength)
  const end = title.slice(-endLength)
  return `${start} ${THREE_DOTS} ${end}`
}

export function ensureHttp(uri: string) {
  if (/^(https?:)?\/\//i.test(uri)) return uri
  return `https://${uri}`
}

export const formatRole = (t: TFunction, isPublisher: boolean, isModerator: boolean): string =>
  isPublisher && isModerator
    ? `${t("common:publisher")}, ${t("common:moderator")}`
    : isPublisher
      ? t("common:publisher")
      : isModerator
        ? t("common:moderator")
        : t("common:user")

export const formatRating = (value: number): string => `${Math.floor(value / 10)} / 5`

export const formatAverageRating = (value: number): string => (value / 10).toFixed(1)
