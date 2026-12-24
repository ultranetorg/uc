import { memo, useMemo } from "react"

import { Slider } from "ui/components"
import { Description, MusicInfo, MusicVolumes, StoreLink } from "ui/components/publication"
import { ReviewsList } from "ui/components/specific"
import { buildFileUrl, buildMusicFields, pickByBrowserLanguage } from "utils"

import { ContentProps } from "../types"

import { buildMediaItems } from "./utils"

export const MusicPublicationContent = memo(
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

    const musicFields = useMemo(() => buildMusicFields(fields), [fields])

    const volumes = useMemo(() => musicFields.volumes ?? [], [musicFields.volumes])

    const sliderItems = useMemo(() => buildMediaItems(fields), [fields])

    const coverSrc = useMemo(
      () => buildFileUrl(musicFields.originalCover ?? volumes[0]?.cover),
      [musicFields.originalCover, volumes],
    )

    // The description in the browser language goes first
    const descriptions = useMemo(() => {
      const all = musicFields.descriptionMaximal.length
        ? musicFields.descriptionMaximal
        : musicFields.descriptionMinimal
      const preferred = pickByBrowserLanguage(all)
      return preferred ? [preferred, ...all.filter(x => x !== preferred)] : []
    }, [musicFields.descriptionMaximal, musicFields.descriptionMinimal])

    return (
      <>
        {/* Left column: cover + site link button */}
        <div className="flex flex-col gap-6">
          <div className="flex h-fit w-full flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6 lg:w-87.5 lg:shrink-0">
            <div className="flex aspect-square items-center justify-center overflow-hidden rounded-lg bg-gray-200">
              {coverSrc ? (
                <img src={coverSrc} alt={productOrPublication.title} className="size-full object-cover" />
              ) : (
                <div className="size-full bg-gray-300" />
              )}
            </div>
          </div>

          {musicFields.uri && (
            <StoreLink to={musicFields.uri} label={t("common:officialSite")} className="capitalize" />
          )}
        </div>

        {/* Right column: music info + volumes and distributives + reviews */}
        <div className="flex min-w-0 flex-1 flex-col gap-6 lg:gap-8">
          {sliderItems.length > 0 && <Slider items={sliderItems} />}

          <MusicInfo t={t} storeId={storeId} productOrPublication={productOrPublication} fields={musicFields} />

          {descriptions.length > 0 && (
            <Description
              key={descriptions[0].language}
              descriptions={descriptions}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}

          {(volumes.length > 0 || musicFields.distributives) && (
            <MusicVolumes t={t} volumes={volumes} distributives={musicFields.distributives} />
          )}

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
