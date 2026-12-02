import { memo, useMemo } from "react"

import { useVideoSelection } from "hooks"
import { DownloadSource } from "types"
import { Slider } from "ui/components"
import { Description, StoreLink, VideoEpisodeReleases, VideoInfo } from "ui/components/publication"
import { DownloadLinks } from "ui/components/publication/SoftwareInfo/components"
import { ReviewsList } from "ui/components/specific"
import { buildFileUrl, pickByBrowserLanguage } from "utils"

import { ContentProps } from "../types"

import {
  buildMediaItems,
  getUrlFrom,
  getVideoEpisodes,
  getVideoFields,
  getVideoPosterId,
  getVideoReleases,
} from "./utils"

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

    const videoFields = useMemo(() => getVideoFields(fields), [fields])

    const episodes = useMemo(() => getVideoEpisodes(fields), [fields])

    const releases = useMemo(() => getVideoReleases(fields), [fields])

    const sliderItems = useMemo(() => buildMediaItems(fields), [fields])

    const officialSite = useMemo(() => getUrlFrom(fields, "uri"), [fields])

    const posterSrc = useMemo(() => buildFileUrl(getVideoPosterId(videoFields)), [videoFields])

    const information = useMemo(() => {
      const description = pickByBrowserLanguage(videoFields.descriptions)
      return description ? [description] : undefined
    }, [videoFields.descriptions])

    const selection = useVideoSelection(episodes, releases)

    const activeRelease = selection.release

    const getLinks = (source: DownloadSource): string[] =>
      activeRelease?.sources.filter(x => x.source === source).map(x => x.uri.trim()) ?? []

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

            {activeRelease && activeRelease.sources.length > 0 && (
              <div className="flex flex-col gap-4">
                <DownloadLinks links={getLinks("rdn")} label={t("downloadFromRdn")} />
                <DownloadLinks links={getLinks("torrent")} label={t("downloadFromTorrent")} />
                <DownloadLinks links={getLinks("ipfs")} label={t("downloadFromIpfs")} />
                <DownloadLinks links={getLinks("web")} label={t("downloadFromWeb")} />
              </div>
            )}
          </div>

          {officialSite && <StoreLink to={officialSite} label={t("common:officialSite")} className="capitalize" />}
        </div>

        {/* Right column: movie info + reviews */}
        <div className="flex min-w-0 flex-1 flex-col gap-6 lg:gap-8">
          {sliderItems.length > 0 && <Slider items={sliderItems} />}

          <VideoInfo
            t={t}
            storeId={storeId}
            productOrPublication={productOrPublication}
            fields={videoFields}
            episodes={episodes}
            releases={releases}
          />

          {information && (
            <Description
              key={information[0].language}
              descriptions={information}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}

          <VideoEpisodeReleases t={t} selection={selection} />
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
