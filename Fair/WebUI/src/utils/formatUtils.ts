import { TFunction } from "i18next"

import { BaseVotableOperation } from "types"

const PLATFORM_DIVIDER = " | "
const SOFTWARE_DELIMITER = ", "
const THREE_DOTS = "..."

export const formatAr = (t: TFunction, approved: number, rejected: number) =>
  `${t("common:approved")}: ${approved} / ${t("common:rejected")}: ${rejected}`

export const formatArShort = (approved: number, rejected: number) => `${approved} / ${rejected}`

// The node counts time in seconds since 2026-01-01 UTC
export const secondsToDate = (seconds: number): Date => new Date(Date.UTC(2026, 0, 1) + seconds * 1000)

export const parseDate = (value: unknown): Date | undefined => {
  if (typeof value !== "string") return undefined
  const date = new Date(value)
  return Number.isNaN(date.getTime()) ? undefined : date
}

export const formatDate = (date: Date): string => new Intl.DateTimeFormat(undefined).format(date)

export const formatDateInSecs = (seconds: number): string =>
  new Intl.DateTimeFormat(undefined).format(secondsToDate(seconds))

export const formatSupportedPlatforms = (platforms: string[], maxItems: number = 3): string =>
  platforms.length > maxItems
    ? platforms.slice(0, maxItems).join(PLATFORM_DIVIDER) + " " + THREE_DOTS
    : platforms.join(PLATFORM_DIVIDER)

const languageNames = new Intl.DisplayNames(navigator.language ? [navigator.language, "en"] : ["en"], {
  type: "language",
  fallback: "none",
})

const formatLanguageByCode_ = (languageCode: string): string | undefined => {
  try {
    const name = languageNames.of(languageCode)
    return name ? name.charAt(0).toLocaleUpperCase(navigator.language || undefined) + name.slice(1) : undefined
  } catch {
    return undefined
  }
}

export const formatLanguagesByCode = (languageCodes: string[]): string | undefined => {
  const names = languageCodes
    .map(x => formatLanguageByCode(x, languageCodes))
    .filter((x): x is string => x !== undefined)
  return names.length > 0 ? names.join(", ") : undefined
}

export const formatLanguageByCode = (languageCode: string, languages: readonly string[] = []): string | undefined => {
  const base = (x: string): string => x.split(/[-_]/)[0].toLowerCase()
  const hasOtherVariants = languages.some(
    x => base(x) === base(languageCode) && x.toLowerCase() !== languageCode.toLowerCase(),
  )
  return formatLanguageByCode_(hasOtherVariants ? languageCode : base(languageCode))
}

export const pickByBrowserLanguage = <T extends { language: string }>(items: readonly T[]): T | undefined => {
  const base = (x: string): string => x.split(/[-_]/)[0].toLowerCase()
  const languages = [...new Set([...(navigator.languages ?? []), navigator.language].filter(Boolean))]

  for (const language of languages) {
    const item =
      items.find(x => x.language.toLowerCase() === language.toLowerCase()) ??
      items.find(x => base(x.language) === base(language))
    if (item) return item
  }

  return items.find(x => base(x.language) === "en") ?? items[0]
}

// ISO 3166-3: former countries, Intl.DisplayNames doesn't know these codes
const FORMER_COUNTRIES: Record<string, string> = {
  AIDJ: "French Afars and Issas",
  ANHH: "Netherlands Antilles",
  BQAQ: "British Antarctic Territory",
  BUMM: "Burma",
  BYAA: "Byelorussian SSR",
  CSHH: "Czechoslovakia",
  CSXX: "Serbia and Montenegro",
  CTKI: "Canton and Enderbury Islands",
  DDDE: "German Democratic Republic",
  DYBJ: "Dahomey",
  FQHH: "French Southern and Antarctic Territories",
  FXFR: "Metropolitan France",
  GEHH: "Gilbert and Ellice Islands",
  HVBF: "Upper Volta",
  JTUM: "Johnston Island",
  MIUM: "Midway Islands",
  NHVU: "New Hebrides",
  NQAQ: "Dronning Maud Land",
  NTHH: "Neutral Zone",
  PCHH: "Pacific Islands Trust Territory",
  PUUM: "United States Miscellaneous Pacific Islands",
  PZPA: "Panama Canal Zone",
  RHZW: "Southern Rhodesia",
  SKIN: "Sikkim",
  SUHH: "USSR",
  TPTL: "East Timor",
  VDVN: "North Vietnam",
  WKUM: "Wake Island",
  YDYE: "South Yemen",
  YUCS: "Yugoslavia",
  ZRCD: "Zaire",
}

const regionNames = new Intl.DisplayNames(navigator.language ? [navigator.language, "en"] : ["en"], {
  type: "region",
  fallback: "none",
})

// ISO 3166-1 alpha-2 or ISO 3166-3 code to a country name, an unknown code is returned as is
export const formatCountryByBrowser = (countryCode: string): string => {
  const code = countryCode.toUpperCase()
  if (code.length === 4) return FORMER_COUNTRIES[code] ?? countryCode

  try {
    return regionNames.of(code) ?? countryCode
  } catch {
    return countryCode
  }
}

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

// Longer than 10 minutes: hours and minutes, otherwise minutes and seconds
export const formatTime = (t: TFunction, seconds: number): string => {
  const isLong = seconds > 10 * 60
  const total = Math.round(isLong ? seconds / 60 : seconds)
  const major = Math.floor(total / 60)
  const minor = total % 60
  const [majorKey, minorKey] = isLong ? ["date:hour", "date:minute"] : ["date:minute", "date:second"]

  const parts = []
  if (major > 0) parts.push(t(majorKey, { count: major }))
  if (minor > 0 || major === 0) parts.push(t(minorKey, { count: minor }))
  return parts.join(" ")
}

export const formatTimeRange = (t: TFunction, minSeconds: number, maxSeconds: number): string => {
  const min = formatTime(t, minSeconds)
  const max = formatTime(t, maxSeconds)
  return min === max ? min : `${min} – ${max}`
}

export const formatOption = (option: BaseVotableOperation, t: TFunction) => {
  return t(`operations:${option.$type}`)
}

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
