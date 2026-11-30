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

/** "English" instead of "American English"; the region is kept only if the list has several variants of the language */
export const formatLanguageWithoutRegion = (language: string, languages: readonly string[] = []): string => {
  const base = (x: string): string => x.split(/[-_]/)[0].toLowerCase()
  const hasOtherVariants = languages.some(x => base(x) === base(language) && x.toLowerCase() !== language.toLowerCase())
  return formatLanguageByBrowser(hasOtherVariants ? language : base(language))
}

/** ISO 3166-1 alpha-2 code to a country name; any other code (e.g. a former country) is returned as is */
export const formatCountryByBrowser = (country: string): string => {
  const locale = navigator.language
  try {
    return (
      new Intl.DisplayNames(locale ? [locale, "en"] : ["en"], { type: "region" }).of(country.toUpperCase()) ?? country
    )
  } catch {
    return country // not a region code
  }
}

export const formatMinutes = (t: TFunction, minutes: number): string => {
  const hours = Math.floor(minutes / 60)
  const rest = minutes % 60

  if (hours === 0) return t("date:minute", { count: rest })

  return rest > 0
    ? t("date:hour", { count: hours }) + " " + t("date:minute", { count: rest })
    : t("date:hour", { count: hours })
}

/** "45–52 minutes", or "45 minutes – 1 hour 52 minutes" if the range crosses an hour */
export const formatMinutesRange = (t: TFunction, from: number, to: number): string => {
  if (from === to) return formatMinutes(t, from)

  return to < 60 ? `${from}–${formatMinutes(t, to)}` : `${formatMinutes(t, from)} – ${formatMinutes(t, to)}`
}

/** S01E02, or E02 if the series has no seasons */
export const formatEpisodeNumber = ({ season, number }: { season?: number; number: number }): string =>
  `${season !== undefined ? `S${String(season).padStart(2, "0")}` : ""}E${String(number).padStart(2, "0")}`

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
