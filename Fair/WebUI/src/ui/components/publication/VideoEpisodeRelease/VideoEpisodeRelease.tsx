import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy, uniq } from "lodash"

import { VideoEpisode, VideoRelease } from "types"
import { DropdownSecondary } from "ui/components"

import { EpisodeInfo } from "./EpisodeInfo"
import { ReleaseInfo } from "./ReleaseInfo"
import { formatEpisode, formatScope, isReleaseOf } from "./utils"

export type VideoEpisodeReleasesProps = {
  t: TFunction
  episodes: VideoEpisode[]
  releases: VideoRelease[]
}

export const VideoEpisodeReleases = memo(({ t, episodes, releases }: VideoEpisodeReleasesProps) => {
  const [selectedRelease, setSelectedRelease] = useState<VideoRelease>()
  const [selectedEpisode, setSelectedEpisode] = useState<VideoEpisode>()

  const sortedEpisodes = useMemo(() => sortBy(episodes, [x => x.season ?? -1, x => x.number ?? 0]), [episodes])
  // The whole series first, then the seasons, then the episodes
  const sortedReleases = useMemo(() => sortBy(releases, [x => x.season ?? -1, x => x.number ?? -1]), [releases])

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

  const isSeries = sortedEpisodes.length > 0
  if (!isSeries && !release) return null

  const releaseItems = sortedReleases.map((x, i) => ({
    value: String(i),
    label: isSeries ? `${x.name} (${formatScope(t, x)})` : x.name,
  }))
  const seasonItems = seasons.map((x, i) => ({
    value: String(i),
    label: x !== undefined ? t("season", { number: x }) : t("episodes"),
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
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:w-44 @lg:shrink-0"
              controlled={true}
              size="medium"
              items={seasonItems}
              value={String(seasons.indexOf(episode?.season))}
              onChange={x => setSelectedEpisode(releaseEpisodes.find(e => e.season === seasons[Number(x.value)]))}
            />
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

      {episode && <EpisodeInfo t={t} episode={episode} />}

      {release ? (
        <div className={episode ? "border-t border-gray-300 pt-4" : undefined}>
          <ReleaseInfo t={t} release={release} />
        </div>
      ) : (
        <span className="text-2sm leading-5 text-gray-500">{t("noReleases")}</span>
      )}
    </div>
  )
})
