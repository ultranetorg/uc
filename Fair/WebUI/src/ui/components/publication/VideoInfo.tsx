import { memo, ReactNode, useMemo } from "react"
import { TFunction } from "i18next"
import { uniq } from "lodash"

import { SvgStarXxs } from "assets"
import { ProductDetails, PublicationDetails, VideoEpisode, VideoFields, VideoRelease } from "types"
import { LinkFullscreen } from "ui/components"
import {
  formatAverageRating,
  formatCountryByBrowser,
  formatDate,
  formatLanguageByBrowser,
  formatLanguageWithoutRegion,
  formatMinutes,
  formatMinutesRange,
  routes,
} from "utils"

import { AuthorImageTitle } from "./SoftwareInfo/components"

const LABEL_CLASSNAME = "w-28 shrink-0 text-2xs font-medium leading-4 sm:w-40"
const VALUE_CLASSNAME = "min-w-0 text-2sm leading-5 wrap-break-word"

type InfoRowProps = {
  label: string
  children: ReactNode
}

const InfoRow = ({ label, children }: InfoRowProps) => (
  <div className="flex gap-3 py-1 sm:gap-6">
    <span className={LABEL_CLASSNAME}>{label}:</span>
    <span className={VALUE_CLASSNAME}>{children}</span>
  </div>
)

export type VideoInfoProps = {
  t: TFunction
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  fields: VideoFields
  episodes: VideoEpisode[]
  releases: VideoRelease[]
}

export const VideoInfo = memo(({ t, storeId, productOrPublication, fields, episodes, releases }: VideoInfoProps) => {
  // The duration of a series is a range of its episodes, the duration of a movie is its own
  const duration = useMemo(() => {
    const durations = episodes.flatMap(x => x.duration ?? [])
    if (durations.length > 0) return formatMinutesRange(t, Math.min(...durations), Math.max(...durations))
    return fields.duration !== undefined ? formatMinutes(t, fields.duration) : undefined
  }, [episodes, fields.duration, t])

  const quality = useMemo(() => uniq(releases.flatMap(x => x.video?.resolution ?? [])), [releases])

  const audioLanguages = useMemo(() => uniq(releases.flatMap(x => x.audios.map(y => y.language))), [releases])

  const subtitleLanguages = useMemo(() => uniq(releases.flatMap(x => x.subtitles.map(y => y.language))), [releases])

  const languages = (values: string[]) => values.map(x => formatLanguageWithoutRegion(x, values)).join(", ")

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      {/* Publisher (account with avatar) */}
      <div className="flex items-center gap-3 py-1 sm:gap-6">
        <span className={LABEL_CLASSNAME}>{t("publisher")}:</span>
        <LinkFullscreen className="min-w-0" to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </div>

      {/* Ratings */}
      {"rating" in productOrPublication && productOrPublication.rating !== undefined && (
        <div className="flex items-center gap-3 py-1 sm:gap-6">
          <span className={LABEL_CLASSNAME}>{t("labels:rating")}</span>
          <span className={`${VALUE_CLASSNAME} flex items-center gap-1 whitespace-nowrap`}>
            {productOrPublication.rating > 0 ? (
              <>
                <span className="font-semibold">{formatAverageRating(productOrPublication.rating)}</span>
                <SvgStarXxs className="fill-favorite" />
              </>
            ) : (
              t("common:na")
            )}
          </span>
        </div>
      )}

      {fields.type && <InfoRow label={t("type")}>{fields.type}</InfoRow>}

      {fields.releaseDate !== undefined && <InfoRow label={t("releaseDate")}>{formatDate(fields.releaseDate)}</InfoRow>}

      {fields.originalLanguage && (
        <InfoRow label={t("originalLanguage")}>{formatLanguageByBrowser(fields.originalLanguage)}</InfoRow>
      )}

      {fields.countries.length > 0 && (
        <InfoRow label={t("countries")}>{fields.countries.map(formatCountryByBrowser).join(", ")}</InfoRow>
      )}

      {fields.genres.length > 0 && <InfoRow label={t("genre")}>{fields.genres.join(", ")}</InfoRow>}

      {duration && <InfoRow label={t("time")}>{duration}</InfoRow>}

      {quality.length > 0 && <InfoRow label={t("quality")}>{quality.join(", ")}</InfoRow>}

      {fields.ageRatings.length > 0 && (
        <InfoRow label={t("ageRating")}>{fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}</InfoRow>
      )}
    </div>
  )
})
