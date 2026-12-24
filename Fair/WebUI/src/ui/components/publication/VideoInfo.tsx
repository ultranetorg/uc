import { memo, useMemo } from "react"
import { TFunction } from "i18next"
import { groupBy, uniq } from "lodash"

import { SvgStarXxs } from "assets"
import { ProductDetails, PublicationDetails, VideoEpisode, VideoFields, VideoRelease } from "types"
import { LinkFullscreen } from "ui/components"
import {
  formatAverageRating,
  formatCountryByBrowser,
  formatDate,
  formatLanguageByCode,
  formatTime,
  formatTimeRange,
  routes,
} from "utils"

import { AuthorImageTitle, InfoRowWide, PartyLinks } from "./components"

export type VideoInfoProps = {
  t: TFunction
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  fields: VideoFields
  episodes: VideoEpisode[]
  releases: VideoRelease[]
}

export const VideoInfo = memo(({ t, storeId, productOrPublication, fields, episodes, releases }: VideoInfoProps) => {
  const duration = useMemo(() => {
    const durations = episodes.flatMap(x => x.duration ?? [])
    if (durations.length > 0) return formatTimeRange(t, Math.min(...durations), Math.max(...durations))
    return fields.duration !== undefined ? formatTime(t, fields.duration) : undefined
  }, [episodes, fields.duration, t])

  const credits = useMemo(() => Object.entries(groupBy(fields.credits ?? [], x => x.type)), [fields.credits])

  const quality = useMemo(() => uniq(releases.flatMap(x => x.resolution ?? [])), [releases])

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <InfoRowWide label={t("publisher")} isCentered={true}>
        <LinkFullscreen className="min-w-0" to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </InfoRowWide>

      {fields.studios && fields.studios.length > 0 && (
        <InfoRowWide label={t("studios")}>
          <PartyLinks parties={fields.studios} />
        </InfoRowWide>
      )}

      {credits.map(([type, parties]) => (
        <InfoRowWide key={type} label={type}>
          <PartyLinks parties={parties} />
        </InfoRowWide>
      ))}

      {"rating" in productOrPublication && productOrPublication.rating !== undefined && (
        <InfoRowWide label={t("rating")} isCentered={true} valueClassName="flex items-center gap-1 whitespace-nowrap">
          {productOrPublication.rating > 0 ? (
            <>
              <span className="font-semibold">{formatAverageRating(productOrPublication.rating)}</span>
              <SvgStarXxs className="fill-favorite" />
            </>
          ) : (
            t("common:na")
          )}
        </InfoRowWide>
      )}

      {fields.type && <InfoRowWide label={t("type")}>{fields.type}</InfoRowWide>}

      {fields.officialReleaseDate && (
        <InfoRowWide label={t("releaseDate")}>{formatDate(fields.officialReleaseDate)}</InfoRowWide>
      )}

      {fields.originalLanguage && (
        <InfoRowWide label={t("originalLanguage")}>{formatLanguageByCode(fields.originalLanguage)}</InfoRowWide>
      )}

      {fields.countries && (
        <InfoRowWide label={t("countries")}>{fields.countries.map(formatCountryByBrowser).join(", ")}</InfoRowWide>
      )}

      {fields.genres && <InfoRowWide label={t("genre")}>{fields.genres.join(", ")}</InfoRowWide>}

      {duration && <InfoRowWide label={t("time")}>{duration}</InfoRowWide>}

      {quality.length > 0 && <InfoRowWide label={t("quality")}>{quality.join(", ")}</InfoRowWide>}

      {fields.ageRatings && (
        <InfoRowWide label={t("ageRating")}>
          {fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}
        </InfoRowWide>
      )}
    </div>
  )
})
