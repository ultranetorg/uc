import { useMemo, useState } from "react"

import { VideoEpisode, VideoEpisodeEntry, VideoRelease, VideoSeason } from "types"

type Selection = {
  seasonKey: string
  number: number
  release: number
}

const hasReleases = (entry: VideoEpisodeEntry): boolean => entry.releases.length > 0

const bySeasonAndNumber = (a: { season?: number; number: number }, b: { season?: number; number: number }): number =>
  (a.season ?? 0) - (b.season ?? 0) || a.number - b.number

/** Episodes and releases grouped by seasons */
const buildSeasons = (episodes: VideoEpisode[], releases: VideoRelease[]): VideoSeason[] => {
  const entries = new Map<string, VideoEpisodeEntry>()

  const getEntry = ({ season, number }: { season?: number; number: number }): VideoEpisodeEntry => {
    const key = `${season ?? "none"}-${number}`
    const entry = entries.get(key) ?? { season, number, releases: [] }
    entries.set(key, entry)
    return entry
  }

  for (const episode of episodes) getEntry(episode).episode = episode
  for (const release of releases) getEntry(release).releases.push(release)

  const seasons = new Map<string, VideoSeason>()
  for (const entry of [...entries.values()].sort(bySeasonAndNumber)) {
    const key = String(entry.season ?? "none")
    const season = seasons.get(key) ?? { key, number: entry.season, entries: [] }
    season.entries.push(entry)
    seasons.set(key, season)
  }
  return [...seasons.values()]
}

/** The first episode that has a release, otherwise the first one */
const pickEntry = ({ entries }: VideoSeason): VideoEpisodeEntry => entries.find(hasReleases) ?? entries[0]

/**
 * The selected season, episode and its release. By default it is the first episode that has a release
 * (S01E01 if available, otherwise the next one and so on)
 */
export const useVideoSelection = (episodes: VideoEpisode[], releases: VideoRelease[]) => {
  const seasons = useMemo(() => buildSeasons(episodes, releases), [episodes, releases])

  const [selection, setSelection] = useState<Selection>()

  const selectedSeason = seasons.find(x => x.key === selection?.seasonKey)
  const season = selectedSeason ?? seasons.find(x => x.entries.some(hasReleases)) ?? seasons[0]
  const selectedEntry = selectedSeason?.entries.find(x => x.number === selection?.number)
  const entry = selectedEntry ?? (season ? pickEntry(season) : undefined)
  const release = (selectedEntry ? entry?.releases[selection?.release ?? 0] : undefined) ?? entry?.releases[0]

  return {
    seasons,
    season,
    entry,
    release,
    onSeasonChange: (key: string) => {
      const next = seasons.find(x => x.key === key)
      if (next) setSelection({ seasonKey: key, number: pickEntry(next).number, release: 0 })
    },
    onEpisodeChange: (number: number) => {
      if (season) setSelection({ seasonKey: season.key, number, release: 0 })
    },
    onReleaseChange: (index: number) => {
      if (season && entry) setSelection({ seasonKey: season.key, number: entry.number, release: index })
    },
  }
}

export type VideoSelection = ReturnType<typeof useVideoSelection>
