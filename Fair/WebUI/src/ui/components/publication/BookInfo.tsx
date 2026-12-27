import { memo, useMemo } from "react"
import { TFunction } from "i18next"
import { groupBy, sum } from "lodash"

import { SvgStarXxs } from "assets"
import { BookFields, ProductDetails, PublicationDetails } from "types"
import { LinkFullscreen } from "ui/components"
import { formatAverageRating, formatLanguageByCode, formatTime, routes } from "utils"

import { formatBookTitle, getVolumeDuration } from "./BookVolumes/utils"
import { AuthorImageTitle, InfoRowWide, PartyLinks } from "./components"

export type BookInfoProps = {
  t: TFunction
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  fields: BookFields
}

export const BookInfo = memo(({ t, storeId, productOrPublication, fields }: BookInfoProps) => {
  // The only book of the product is described here, several books are described in BookVolumes
  const book = fields.volumes?.length === 1 ? fields.volumes[0] : undefined

  const credits = useMemo(
    () => Object.entries(groupBy([...(fields.credits ?? []), ...(book?.credits ?? [])], x => x.type)),
    [book, fields.credits],
  )

  const duration = useMemo(() => sum(fields.volumes?.map(x => getVolumeDuration(x) ?? 0)), [fields.volumes])

  const year = fields.officialReleaseYear

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <InfoRowWide label={t("publisher")} isCentered={true}>
        <LinkFullscreen className="min-w-0" to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </InfoRowWide>

      {fields.publishers && (
        <InfoRowWide label={t("publishingHouse")}>
          <PartyLinks parties={fields.publishers} />
        </InfoRowWide>
      )}

      {fields.authors && (
        <InfoRowWide label={t("bookAuthor", { count: fields.authors.length })}>
          <PartyLinks parties={fields.authors} />
        </InfoRowWide>
      )}

      {fields.series && (
        <InfoRowWide label={t("series")}>
          {fields.series.title}
          {book?.number !== undefined && ` (${t("bookNumberOf", { number: book.number, total: fields.series.total })})`}
        </InfoRowWide>
      )}

      {book && <InfoRowWide label={t("bookTitle")}>{formatBookTitle(book, fields.originalLanguage)}</InfoRowWide>}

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

      {book?.isbn && <InfoRowWide label={t("isbn")}>{book.isbn}</InfoRowWide>}

      {fields.type && <InfoRowWide label={t("type")}>{fields.type}</InfoRowWide>}

      {fields.genres && <InfoRowWide label={t("genre")}>{fields.genres.join(", ")}</InfoRowWide>}

      {year !== undefined && (
        <InfoRowWide label={t("firstPublished")}>{year < 0 ? t("yearBc", { year: -year }) : year}</InfoRowWide>
      )}

      {fields.originalLanguage && (
        <InfoRowWide label={t("originalLanguage")}>{formatLanguageByCode(fields.originalLanguage)}</InfoRowWide>
      )}

      {book?.pages !== undefined && <InfoRowWide label={t("pages")}>{book.pages}</InfoRowWide>}

      {duration > 0 && <InfoRowWide label={t("time")}>{formatTime(t, duration)}</InfoRowWide>}

      {fields.formats && <InfoRowWide label={t("format")}>{fields.formats.join(", ")}</InfoRowWide>}

      {fields.ageRatings && (
        <InfoRowWide label={t("ageRating")}>
          {fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}
        </InfoRowWide>
      )}
    </div>
  )
})
