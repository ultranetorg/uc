import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy, uniq } from "lodash"

import { VideoEpisode, VideoMovie, VideoRelease } from "types"
import { DropdownSecondary } from "ui/components"

import { EpisodeInfo } from "./EpisodeInfo"
import { ReleaseInfo } from "./ReleaseInfo"
import { formatEpisode, formatScope, formatSeason, isReleaseOf } from "./utils"

export type VideoEpisodeReleasesProps = {
  t: TFunction
  episodes: VideoEpisode[]
  movie?: VideoMovie
  releases: VideoRelease[]
}

export const VideoEpisodeReleases = memo(({ t, episodes, movie, releases }: VideoEpisodeReleasesProps) => {
  const [selectedRelease, setSelectedRelease] = useState<VideoRelease>()
  const [selectedEpisode, setSelectedEpisode] = useState<VideoEpisode>()

  const sortedEpisodes = useMemo(() => sortBy(episodes, [x => x.season ?? -1, x => x.number ?? 0]), [episodes])
  // The whole series first, then the seasons, then the episodes
  const sortedReleases = useMemo(
    () => sortBy(releases, [x => x.seasons[0]?.number ?? -1, x => x.seasons[0]?.episodes[0] ?? -1]),
    [releases],
  )

  const release = selectedRelease && sortedReleases.includes(selectedRelease) ? selectedRelease : sortedReleases[0]

  const releaseEpisodes = useMemo(
    () => (release ? sortedEpisodes.filter(x => isReleaseOf(release, x)) : sortedEpisodes),
    [release, sortedEpisodes],
  )
  const seasons = useMemo(() => uniq(releaseEpisodes.map(x => x.season)), [releaseEpisodes])

  // The selected episode is kept while the release has it
  const episode = selectedEpisode && releaseEpisodes.includes(selectedEpisode) ? selectedEpisode : releaseEpisodes[0]
  const seasonEpisodes = useMemo(
    () => releaseEpisodes.filter(x => x.season === episode?.season),
    [releaseEpisodes, episode?.season],
  )

  const isSeries = sortedEpisodes.length > 0 || releases.some(x => x.seasons.length > 0)
  if (!isSeries && !movie && !release) return null

  const info = isSeries ? episode : movie

  const releaseItems = sortedReleases.map((x, i) => ({
    value: String(i),
    label: isSeries ? `${x.name} (${formatScope(t, x, sortedEpisodes)})` : x.name,
  }))
  const seasonItems = seasons.map((x, i) => ({
    value: String(i),
    label:
      formatSeason(
        t,
        releaseEpisodes.find(e => e.season === x)!,
      ) ?? t("episodes"),
  }))
  const episodeItems = seasonEpisodes.map((x, i) => ({ value: String(i), label: formatEpisode(t, x) }))

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <span className="text-xl leading-6 font-semibold">{isSeries ? t("episodes") : t("releases")}</span>

      {(releaseItems.length > 1 || seasonItems.length > 1 || episodeItems.length > 1) && (
        <div className="flex flex-col gap-3 @lg:flex-row @lg:flex-wrap">
          {releaseItems.length > 1 && (
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:w-full"
              controlled={true}
              size="medium"
              items={releaseItems}
              value={String(sortedReleases.indexOf(release))}
              onChange={x => setSelectedRelease(sortedReleases[Number(x.value)])}
            />
          )}
          {seasonItems.length > 1 && (
            <div className="min-w-0 @lg:grid @lg:max-w-1/2 @lg:shrink-0">
              <DropdownSecondary
                isMulti={false}
                className="min-w-0"
                controlled={true}
                size="medium"
                items={seasonItems}
                value={String(seasons.indexOf(episode?.season))}
                onChange={x => setSelectedEpisode(releaseEpisodes.find(e => e.season === seasons[Number(x.value)]))}
              />
              {/* Invisible labels make the dropdown as wide as the longest season, whichever is selected */}
              <div
                aria-hidden={true}
                className="invisible hidden h-0 overflow-hidden pr-12 pl-4.5 text-2sm font-medium whitespace-nowrap @lg:block"
              >
                {seasonItems.map(x => (
                  <div key={x.value}>{x.label}</div>
                ))}
              </div>
            </div>
          )}
          {episodeItems.length > 1 && (
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:flex-1"
              controlled={true}
              size="medium"
              items={episodeItems}
              value={String(seasonEpisodes.indexOf(episode!))}
              onChange={x => setSelectedEpisode(seasonEpisodes[Number(x.value)])}
            />
          )}
        </div>
      )}

      {info && <EpisodeInfo t={t} episode={info} />}

      {release ? (
        <div className={info ? "border-t border-gray-300 pt-4" : undefined}>
          <ReleaseInfo t={t} release={release} scope={isSeries ? formatScope(t, release, sortedEpisodes) : undefined} />
        </div>
      ) : (
        <span className="text-2sm leading-5 text-gray-500">{t("noReleases")}</span>
      )}
    </div>
  )
})
