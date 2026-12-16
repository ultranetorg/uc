import { memo, useMemo } from "react"
import { TFunction } from "i18next"
import { uniq } from "lodash"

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

import {
  AuthorImageTitle,
  InfoRow as InfoRowComponent,
  InfoRowProps as InfoRowComponentProps,
  PartyLinks,
} from "./components"

type InfoRowProps = Omit<InfoRowComponentProps, "labelClassName">

const InfoRow = memo((props: InfoRowProps) => <InfoRowComponent labelClassName={"sm:w-30"} {...props} />)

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

  const quality = useMemo(() => uniq(releases.flatMap(x => x.resolution ?? [])), [releases])

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <InfoRow label={t("publisher")} isCentered={true}>
        <LinkFullscreen className="min-w-0" to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </InfoRow>

      {fields.studios && fields.studios.length > 0 && (
        <InfoRow label={t("studios")}>
          <PartyLinks parties={fields.studios} />
        </InfoRow>
      )}

      {"rating" in productOrPublication && productOrPublication.rating !== undefined && (
        <InfoRow label={t("rating")} isCentered={true} valueClassName="flex items-center gap-1 whitespace-nowrap">
          {productOrPublication.rating > 0 ? (
            <>
              <span className="font-semibold">{formatAverageRating(productOrPublication.rating)}</span>
              <SvgStarXxs className="fill-favorite" />
            </>
          ) : (
            t("common:na")
          )}
        </InfoRow>
      )}

      {fields.type && <InfoRow label={t("type")}>{fields.type}</InfoRow>}

      {fields.officialReleaseDate && (
        <InfoRow label={t("releaseDate")}>{formatDate(fields.officialReleaseDate)}</InfoRow>
      )}

      {fields.originalLanguage && (
        <InfoRow label={t("originalLanguage")}>{formatLanguageByCode(fields.originalLanguage)}</InfoRow>
      )}

      {fields.countries && fields.countries.length > 0 && (
        <InfoRow label={t("countries")}>{fields.countries.map(formatCountryByBrowser).join(", ")}</InfoRow>
      )}

      {fields.genres && fields.genres.length > 0 && <InfoRow label={t("genre")}>{fields.genres.join(", ")}</InfoRow>}

      {duration && <InfoRow label={t("time")}>{duration}</InfoRow>}

      {quality.length > 0 && <InfoRow label={t("quality")}>{quality.join(", ")}</InfoRow>}

      {fields.ageRatings && fields.ageRatings.length > 0 && (
        <InfoRow label={t("ageRating")}>{fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}</InfoRow>
      )}
    </div>
  )
})
