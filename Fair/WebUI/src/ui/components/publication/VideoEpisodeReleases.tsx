import { memo, ReactNode, useMemo } from "react"
import { TFunction } from "i18next"

import { VideoSelection } from "hooks"
import { VideoEpisodeEntry, VideoRelease } from "types"
import { DropdownSecondary } from "ui/components"
import { buildFileUrl, formatDate, formatLanguageWithoutRegion, formatMinutes, pickByBrowserLanguage } from "utils"

import { Row } from "./GameDetails/Row"
import { LABEL_CLASSNAME } from "./GameDetails/styles"

const getEpisodeTitle = ({ episode }: VideoEpisodeEntry): string | undefined =>
  episode ? (pickByBrowserLanguage(episode.titles)?.text ?? episode.originalTitle) : undefined

const formatEpisode = (t: TFunction, entry: VideoEpisodeEntry): string => {
  const title = getEpisodeTitle(entry)
  return title ? `${entry.number}. ${title}` : `${t("episode")} ${entry.number}`
}

type TracksTableProps = {
  label: string
  columns: string[]
  rows: ReactNode[][]
}

const TracksTable = memo(({ label, columns, rows }: TracksTableProps) => (
  <div className="flex flex-col gap-2">
    <span className={LABEL_CLASSNAME}>{label}</span>
    <div className="overflow-x-auto rounded-lg border border-gray-300 bg-white">
      <table className="w-full text-left text-xs leading-4">
        <thead className="bg-gray-200 font-medium">
          <tr>
            {columns.map(x => (
              <th key={x} className="p-2 font-medium">
                {x}
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="divide-y divide-gray-300">
          {rows.map((cells, i) => (
            <tr key={i}>
              {cells.map((cell, j) => (
                <td key={j} className="p-2">
                  {cell}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  </div>
))

type EpisodeInfoProps = {
  t: TFunction
  entry: VideoEpisodeEntry
}

const EpisodeInfo = memo(({ t, entry }: EpisodeInfoProps) => {
  const { episode } = entry

  if (!episode) return null

  const title = getEpisodeTitle(entry)
  const description = pickByBrowserLanguage(episode.descriptions)?.text
  const stillSrc = buildFileUrl(episode.stillId)
  const details = [
    episode.duration !== undefined ? formatMinutes(t, episode.duration) : undefined,
    episode.releaseDate !== undefined ? formatDate(episode.releaseDate) : undefined,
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
          {formatEpisode(t, entry)}
          {episode.originalTitle && episode.originalTitle !== title && (
            <span className="font-normal text-gray-500"> ({episode.originalTitle})</span>
          )}
        </span>
        {details.length > 0 && <span className="text-2xs leading-4 text-gray-500">{details.join(" · ")}</span>}
        {description && <span className="text-2sm leading-5 whitespace-pre-line">{description}</span>}
      </div>
    </div>
  )
})

type ReleaseInfoProps = {
  t: TFunction
  release: VideoRelease
}

const ReleaseInfo = memo(({ t, release }: ReleaseInfoProps) => {
  const stream = [release.video?.resolution, release.video?.codec].filter(Boolean).join(" · ")
  const audioLanguages = release.audios.map(x => x.language)
  const subtitleLanguages = release.subtitles.map(x => x.language)

  return (
    <div className="flex flex-col gap-4">
      <Row label={t("release")}>{release.name}</Row>
      {release.date !== undefined && <Row label={t("releaseDate")}>{formatDate(release.date)}</Row>}
      {release.duration !== undefined && <Row label={t("time")}>{formatMinutes(t, release.duration)}</Row>}
      {stream && <Row label={t("video")}>{stream}</Row>}
      {release.audios.length > 0 && (
        <TracksTable
          label={t("audio")}
          columns={[t("type"), t("language"), t("author"), t("format")]}
          rows={release.audios.map(x => [
            x.type,
            formatLanguageWithoutRegion(x.language, audioLanguages),
            x.author,
            x.format,
          ])}
        />
      )}
      {release.subtitles.length > 0 && (
        <TracksTable
          label={t("subtitles")}
          columns={[t("type"), t("language"), t("author")]}
          rows={release.subtitles.map(x => [
            x.type,
            formatLanguageWithoutRegion(x.language, subtitleLanguages),
            x.author,
          ])}
        />
      )}
    </div>
  )
})

export type VideoEpisodeReleasesProps = {
  t: TFunction
  selection: VideoSelection
}

/** The selected season and episode (poster, title, description) with a release of the episode to choose from */
export const VideoEpisodeReleases = memo(({ t, selection }: VideoEpisodeReleasesProps) => {
  const { seasons, season, entry, release, onSeasonChange, onEpisodeChange, onReleaseChange } = selection

  const seasonItems = useMemo(
    () =>
      seasons.map(x => ({
        value: x.key,
        label: x.number !== undefined ? t("season", { number: x.number }) : t("episodes"),
      })),
    [seasons, t],
  )

  const episodeItems = useMemo(
    () => season?.entries.map(x => ({ value: String(x.number), label: formatEpisode(t, x) })) ?? [],
    [season, t],
  )

  const releaseItems = useMemo(
    () => entry?.releases.map((x, i) => ({ value: String(i), label: x.name })) ?? [],
    [entry],
  )

  if (!season || !entry) return null

  // A movie has the only "episode" without any data, only its releases are of interest
  const isSeries = seasons.length > 1 || season.entries.length > 1 || entry.episode !== undefined

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <span className="text-xl leading-6 font-semibold">{isSeries ? t("episodes") : t("releases")}</span>

      {(seasonItems.length > 1 || episodeItems.length > 1 || releaseItems.length > 1) && (
        <div className="flex flex-col gap-3 @lg:flex-row @lg:flex-wrap">
          {seasonItems.length > 1 && (
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:w-44 @lg:shrink-0"
              controlled={true}
              size="medium"
              items={seasonItems}
              value={season.key}
              onChange={x => onSeasonChange(x.value!)}
            />
          )}
          {episodeItems.length > 1 && (
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:flex-1"
              controlled={true}
              size="medium"
              items={episodeItems}
              value={String(entry.number)}
              onChange={x => onEpisodeChange(Number(x.value))}
            />
          )}
          {releaseItems.length > 1 && (
            <DropdownSecondary
              isMulti={false}
              className="min-w-0 @lg:w-full"
              controlled={true}
              size="medium"
              items={releaseItems}
              value={String(entry.releases.indexOf(release!))}
              onChange={x => onReleaseChange(Number(x.value))}
            />
          )}
        </div>
      )}

      <EpisodeInfo t={t} entry={entry} />

      {release ? (
        <div className={entry.episode ? "border-t border-gray-300 pt-4" : undefined}>
          <ReleaseInfo t={t} release={release} />
        </div>
      ) : (
        <span className="text-2sm leading-5 text-gray-500">{t("noReleases")}</span>
      )}
    </div>
  )
})
