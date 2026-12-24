import { memo, useMemo } from "react"

import { BookInfo, BookVolumes, Description, StoreLink } from "ui/components/publication"
import { ReviewsList } from "ui/components/specific"
import { buildBookFields, buildFileUrl, pickByBrowserLanguage } from "utils"

import { ContentProps } from "../types"

export const BookPublicationContent = memo(
  ({
    t,
    storeId,
    productOrPublication,
    isReviewsLoading,
    reviews,
    error,
    onLeaveReview,
    onShowMore,
    hasMoreReviews,
  }: ContentProps) => {
    const fields = productOrPublication.fields

    const bookFields = useMemo(() => buildBookFields(fields), [fields])

    const volumes = useMemo(() => bookFields.volumes ?? [], [bookFields.volumes])

    const coverSrc = buildFileUrl(bookFields.originalCover ?? volumes[0]?.cover)

    // The description in the browser language goes first
    const descriptions = useMemo(() => {
      const all =
        [
          bookFields.descriptionMaximal,
          volumes.length === 1 ? volumes[0].descriptions : [],
          bookFields.descriptionMinimal,
        ].find(x => x.length > 0) ?? []
      const preferred = pickByBrowserLanguage(all)
      return preferred ? [preferred, ...all.filter(x => x !== preferred)] : []
    }, [bookFields.descriptionMaximal, bookFields.descriptionMinimal, volumes])

    return (
      <>
        {/* Left column: cover + site link button */}
        <div className="flex flex-col gap-6">
          <div className="flex h-fit w-full flex-col gap-6 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6 lg:w-87.5 lg:shrink-0">
            <div className="flex h-96 items-center justify-center overflow-hidden rounded-lg bg-gray-200 sm:h-112.5">
              {coverSrc ? (
                <img src={coverSrc} alt={productOrPublication.title} className="size-full object-cover" />
              ) : (
                <div className="size-full bg-gray-300" />
              )}
            </div>
          </div>

          {bookFields.uri && <StoreLink to={bookFields.uri} label={t("common:officialSite")} className="capitalize" />}
        </div>

        {/* Right column: book info + volumes, chapters and distributives + reviews */}
        <div className="flex min-w-0 flex-1 flex-col gap-6 lg:gap-8">
          <BookInfo t={t} storeId={storeId} productOrPublication={productOrPublication} fields={bookFields} />

          {descriptions.length > 0 && (
            <Description
              key={descriptions[0].language}
              descriptions={descriptions}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}

          <BookVolumes
            t={t}
            volumes={volumes}
            originalLanguage={bookFields.originalLanguage}
            distributives={bookFields.distributives}
          />

          {(reviews || isReviewsLoading) && onLeaveReview && (
            <ReviewsList
              isLoading={!!isReviewsLoading}
              reviews={reviews}
              error={error}
              onLeaveReviewClick={onLeaveReview}
              leaveReviewLabel={t("writeReview")}
              noReviewsLabel={t("noReviews")}
              reviewLabel={t("review", { count: reviews?.totalItems })}
              showMoreReviewsLabel={t("showMoreReviews")}
              onShowMore={onShowMore}
              hasMoreReviews={hasMoreReviews}
            />
          )}
        </div>
      </>
    )
  },
)
