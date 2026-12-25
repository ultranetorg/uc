import { memo } from "react"
import { TFunction } from "i18next"

import { VideoEpisode } from "types"
import { buildFileUrl, formatDate, formatTime, pickByBrowserLanguage } from "utils"

import { formatCredits } from "../MusicVolumes/utils"

import { formatEpisode, formatSeason, getEpisodeTitle } from "./utils"

type EpisodeInfoProps = {
  t: TFunction
  episode: VideoEpisode
}

export const EpisodeInfo = memo(({ t, episode }: EpisodeInfoProps) => {
  const title = getEpisodeTitle(episode)
  const description = pickByBrowserLanguage(episode.descriptions)?.text
  const stillSrc = buildFileUrl(episode.still)
  const credits = formatCredits(episode.credits)
  const details = [
    formatSeason(t, episode),
    episode.duration !== undefined ? formatTime(t, episode.duration) : undefined,
    episode.date !== undefined ? formatDate(episode.date) : undefined,
  ].filter(Boolean)

  return (
    <div className="flex flex-col gap-4 @lg:flex-row">
      {stillSrc && (
        <img
          src={stillSrc}
          alt={title}
          className="aspect-video w-full max-w-sm shrink-0 rounded object-cover @lg:w-56"
        />
      )}
      <div className="flex min-w-0 flex-col gap-1">
        <span className="text-base leading-6 font-medium wrap-break-word">
          {formatEpisode(t, episode)}
          {episode.originalTitle && episode.originalTitle !== title && (
            <span className="font-normal text-gray-500"> ({episode.originalTitle})</span>
          )}
        </span>
        {details.length > 0 && <span className="text-2xs leading-4 text-gray-500">{details.join(" · ")}</span>}
        {credits && <span className="text-2xs leading-4 text-gray-500">{credits}</span>}
        {description && <span className="text-2sm leading-5 whitespace-pre-line">{description}</span>}
      </div>
    </div>
  )
})
