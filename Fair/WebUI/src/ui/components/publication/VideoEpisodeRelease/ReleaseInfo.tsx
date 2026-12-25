import { memo } from "react"
import { TFunction } from "i18next"

import { VideoRelease } from "types"
import { formatDate, formatLanguageByCode } from "utils"

import { InfoRow } from "../components"
import { DistributivesList } from "../ReleasesInfo"

import { TracksTable } from "./TracksTable"

export interface ReleaseInfoProps {
  t: TFunction
  release: VideoRelease
  scope?: string // which seasons and episodes, if a series
}

const formatLanguage = (language: string | undefined, languages: (string | undefined)[]): string | undefined =>
  language
    ? (formatLanguageByCode(
        language,
        languages.filter(x => x !== undefined),
      ) ?? language)
    : undefined

export const ReleaseInfo = memo(({ t, release, scope }: ReleaseInfoProps) => {
  const stream = [release.resolution, release.codec].filter(Boolean).join(" · ")
  const audioLanguages = release.audio.map(x => x.language)
  const subtitleLanguages = release.subtitles.map(x => x.language)

  return (
    <div className="flex flex-col gap-4">
      {scope && <InfoRow label={t("includes")}>{scope}</InfoRow>}
      {release.date !== undefined && <InfoRow label={t("releaseDate")}>{formatDate(release.date)}</InfoRow>}
      {stream && <InfoRow label={t("video")}>{stream}</InfoRow>}
      {release.audio.length > 0 && (
        <TracksTable
          label={t("audio")}
          columns={[t("type"), t("language"), t("author"), t("format")]}
          rows={release.audio.map(x => [x.type, formatLanguage(x.language, audioLanguages), x.author, x.format])}
        />
      )}
      {release.subtitles.length > 0 && (
        <TracksTable
          label={t("subtitles")}
          columns={[t("type"), t("language"), t("author")]}
          rows={release.subtitles.map(x => [x.type, formatLanguage(x.language, subtitleLanguages), x.author])}
        />
      )}
      <DistributivesList distributives={release.distributives} />
    </div>
  )
})
