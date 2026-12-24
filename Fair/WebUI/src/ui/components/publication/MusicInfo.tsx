import { memo, useMemo } from "react"
import { TFunction } from "i18next"
import { groupBy, sum } from "lodash"

import { SvgStarXxs } from "assets"
import { MusicFields, ProductDetails, PublicationDetails } from "types"
import { LinkFullscreen } from "ui/components"
import { formatAverageRating, formatDate, formatLanguageByCode, formatTime, routes } from "utils"

import { AuthorImageTitle, InfoRowWide, PartyLinks } from "./components"

export type MusicInfoProps = {
  t: TFunction
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  fields: MusicFields
}

export const MusicInfo = memo(({ t, storeId, productOrPublication, fields }: MusicInfoProps) => {
  // Performers, composers, producers etc., each role in its own row
  const credits = useMemo(() => Object.entries(groupBy(fields.credits ?? [], x => x.type)), [fields.credits])

  const duration = useMemo(() => {
    if (!fields.volumes) return undefined
    const durations = fields.volumes.flatMap(x => x.tracks).flatMap(x => x.duration ?? [])
    return durations.length > 0 ? formatTime(t, sum(durations)) : undefined
  }, [fields.volumes, t])

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <InfoRowWide label={t("publisher")} isCentered={true}>
        <LinkFullscreen className="min-w-0" to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </InfoRowWide>

      {fields.artists && (
        <InfoRowWide label={t("artist", { count: fields.artists.length })}>
          <PartyLinks parties={fields.artists} />
        </InfoRowWide>
      )}

      {credits.map(([type, parties]) => (
        <InfoRowWide key={type} label={type}>
          <PartyLinks parties={parties} />
        </InfoRowWide>
      ))}

      {fields.labels && fields.labels.length > 0 && (
        <InfoRowWide label={t("label")}>
          <PartyLinks parties={fields.labels} />
        </InfoRowWide>
      )}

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

      {fields.catalogNumber && <InfoRowWide label={t("catalogNumber")}>{fields.catalogNumber}</InfoRowWide>}

      {fields.barcode && <InfoRowWide label={t("barcode")}>{fields.barcode}</InfoRowWide>}

      {fields.albumNumber !== undefined && <InfoRowWide label={t("albumNumber")}>{fields.albumNumber}</InfoRowWide>}

      {fields.type && <InfoRowWide label={t("type")}>{fields.type}</InfoRowWide>}

      {fields.genres && <InfoRowWide label={t("genre")}>{fields.genres.join(", ")}</InfoRowWide>}

      {fields.officialReleaseDate && (
        <InfoRowWide label={t("releaseDate")}>{formatDate(fields.officialReleaseDate)}</InfoRowWide>
      )}

      {fields.originalLanguage && (
        <InfoRowWide label={t("originalLanguage")}>{formatLanguageByCode(fields.originalLanguage)}</InfoRowWide>
      )}

      {duration && <InfoRowWide label={t("time")}>{duration}</InfoRowWide>}

      {fields.formats && <InfoRowWide label={t("format")}>{fields.formats.join(", ")}</InfoRowWide>}

      {fields.ageRatings && (
        <InfoRowWide label={t("ageRating")}>
          {fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}
        </InfoRowWide>
      )}
    </div>
  )
})
