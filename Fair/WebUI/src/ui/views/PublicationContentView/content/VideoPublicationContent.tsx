import { memo, useMemo } from "react"

import { Slider } from "ui/components"
import { Description, StoreLink, VideoEpisodeReleases, VideoInfo } from "ui/components/publication"
import { ReviewsList } from "ui/components/specific"
import { buildFileUrl, buildVideoFields, pickByBrowserLanguage } from "utils"

import { ContentProps } from "../types"

import { buildMediaItems } from "./utils"

export const VideoPublicationContent = memo(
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

    const videoFields = useMemo(() => buildVideoFields(fields), [fields])

    const releases = useMemo(() => videoFields.releases ?? [], [videoFields.releases])

    const sliderItems = useMemo(() => buildMediaItems(fields), [fields])

    const posterSrc = useMemo(
      () => buildFileUrl(videoFields.originalPoster ?? videoFields.posters[0]?.id),
      [videoFields.originalPoster, videoFields.posters],
    )

    // The description in the browser language goes first
    const descriptions = useMemo(() => {
      const all = videoFields.descriptionMaximal.length
        ? videoFields.descriptionMaximal
        : videoFields.descriptionMinimal
      const preferred = pickByBrowserLanguage(all)
      return preferred ? [preferred, ...all.filter(x => x !== preferred)] : []
    }, [videoFields.descriptionMaximal, videoFields.descriptionMinimal])

    return (
      <>
        {/* Left column: poster + download buttons + site link button */}
        <div className="flex flex-col gap-6">
          <div className="flex h-fit w-full flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6 lg:w-87.5 lg:shrink-0">
            <div className="flex h-96 items-center justify-center overflow-hidden rounded-lg bg-gray-200 sm:h-112.5">
              {posterSrc ? (
                <img src={posterSrc} alt={productOrPublication.title} className="size-full object-cover" />
              ) : (
                <div className="size-full bg-gray-300" />
              )}
            </div>
          </div>

          {videoFields.uri && (
            <StoreLink to={videoFields.uri} label={t("common:officialSite")} className="capitalize" />
          )}
        </div>

        {/* Right column: movie info + reviews */}
        <div className="flex min-w-0 flex-1 flex-col gap-6 lg:gap-8">
          {sliderItems.length > 0 && <Slider items={sliderItems} />}

          <VideoInfo
            t={t}
            storeId={storeId}
            productOrPublication={productOrPublication}
            fields={videoFields}
            episodes={videoFields.episodes}
            releases={releases}
          />

          {descriptions.length > 0 && (
            <Description
              key={descriptions[0].language}
              descriptions={descriptions}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}

          <VideoEpisodeReleases t={t} episodes={videoFields.episodes} movie={videoFields.movie} releases={releases} />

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
