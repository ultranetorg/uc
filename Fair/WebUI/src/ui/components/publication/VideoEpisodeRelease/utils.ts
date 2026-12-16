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

export const formatScope = (t: TFunction, release: VideoRelease): string => {
  if (release.number === undefined) {
    return release.season !== undefined ? t("season", { number: release.season }) : t("wholeSeries")
  }

  const episode = `${t("episode")} ${release.number}`
  return release.season !== undefined ? `${t("season", { number: release.season })}, ${episode}` : episode
}

export const isReleaseOf = (release: VideoRelease, episode: VideoEpisode | undefined): boolean =>
  !episode ||
  (release.number === undefined
    ? release.season === undefined || release.season === episode.season
    : release.season === episode.season && release.number === episode.number)
