import { TFunction } from "i18next"

import { VideoEpisode, VideoRelease } from "types"
import { pickByBrowserLanguage } from "utils"

export const getEpisodeTitle = (episode: VideoEpisode): string | undefined =>
  pickByBrowserLanguage(episode.titles)?.text ?? episode.originalTitle

export const formatEpisode = (t: TFunction, episode: VideoEpisode): string => {
  const title = getEpisodeTitle(episode)
  const number = episode.number ?? ""
  return title ? (number !== "" ? `${number}. ${title}` : title) : `${t("episode")} ${number}`.trim()
}

export const formatSeason = (t: TFunction, { season, seasonTitle }: VideoEpisode): string | undefined => {
  const label = season !== undefined ? t("season", { number: season }) : undefined
  return label && seasonTitle && seasonTitle !== label ? `${label}. ${seasonTitle}` : (label ?? seasonTitle)
}

// 1–3, 5
const formatRanges = (numbers: number[]): string => {
  const ranges: [number, number][] = []
  for (const x of numbers) {
    const last = ranges[ranges.length - 1]
    if (last && x === last[1] + 1) last[1] = x
    else ranges.push([x, x])
  }
  return ranges.map(([from, to]) => (from === to ? String(from) : `${from}–${to}`)).join(", ")
}

// "Season 1; Season 2, episodes 1–5 of 10"
export const formatScope = (t: TFunction, release: VideoRelease, episodes: VideoEpisode[]): string => {
  if (release.seasons.length === 0) return t("wholeSeries")

  return release.seasons
    .map(x => {
      const season = t("season", { number: x.number })
      if (x.episodes.length === 0) return season

      const total = episodes.find(e => e.season === x.number)?.seasonTotal
      const numbers = formatRanges(x.episodes)
      const label = x.episodes.length === 1 ? t("releaseEpisode", { numbers }) : t("releaseEpisodes", { numbers })
      return `${season}, ${total !== undefined ? t("numberOf", { number: label, total }) : label}`
    })
    .join("; ")
}

export const isReleaseOf = (release: VideoRelease, episode: VideoEpisode): boolean =>
  release.seasons.length === 0 ||
  release.seasons.some(
    x =>
      x.number === episode.season &&
      (x.episodes.length === 0 || (episode.number !== undefined && x.episodes.includes(episode.number))),
  )
