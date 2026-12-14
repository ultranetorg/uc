import { memo, useMemo, useState } from "react"
import { Trans } from "react-i18next"

import { SvgImageSlash4Xl } from "assets"
import { CommentContextMenuProps, Slider, TextModal } from "ui/components"
import { Description, GameInfo, StoreLink, ReleasesInfo, EulaButton, GameDetails } from "ui/components/publication"
import { CommentContextThreeDotsMenu, ReviewsList } from "ui/components/specific"
import { buildFileUrl, buildGameFields } from "utils"

import { ContentProps } from "../types"

import { buildMediaItems, getSupportedOSes } from "./utils"

export const GamePublicationContent = memo(
  ({
    t,
    storeId,
    productOrPublication,
    isReviewsLoading,
    reviews,
    error,
    onLeaveReview,
    onEditReview,
    onDeleteReview,
    onShowMore,
    hasMoreReviews,
  }: ContentProps) => {
    const [isEulaOpen, setIsEulaOpen] = useState(false)

    const gameFields = useMemo(() => buildGameFields(productOrPublication.fields), [productOrPublication.fields])
    const coverUrl = useMemo(() => buildFileUrl(gameFields.cover), [gameFields.cover])
    const sliderItems = useMemo(() => buildMediaItems(productOrPublication.fields), [productOrPublication.fields])
    const supportedOSes = useMemo<string | undefined>(
      () => getSupportedOSes(gameFields.releases),
      [gameFields.releases],
    )

    const commentContextMenu = useMemo(
      () => (props: CommentContextMenuProps) =>
        onEditReview ? (
          <CommentContextThreeDotsMenu
            {...props}
            publicationId={productOrPublication.id}
            onEditReview={onEditReview}
            onDeleteReview={onDeleteReview!}
          />
        ) : undefined,
      [onDeleteReview, onEditReview, productOrPublication.id],
    )

    return (
      <>
        <div className="flex min-w-0 flex-1 flex-col gap-6 lg:gap-8">
          {sliderItems.length > 0 ? (
            <Slider items={sliderItems} />
          ) : (
            <div className="flex aspect-750/416 w-full flex-col items-center justify-center gap-6 rounded-lg bg-[#7E8095] p-4 text-center text-2xs text-gray-300 select-none lg:max-w-187.5">
              <SvgImageSlash4Xl className="stroke-[#A2A4AF]" />
              <Trans ns="publicationPage" i18nKey={"noScreenshots"} components={{ br: <br /> }} />
            </div>
          )}
          {gameFields.descriptionMaximal && gameFields.descriptionMaximal.length > 0 && (
            <Description
              descriptions={gameFields.descriptionMaximal}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}
          {gameFields.releases && gameFields.releases.length > 0 && (
            <ReleasesInfo label={t("downloads")} releases={gameFields.releases} />
          )}
          {(reviews || isReviewsLoading) && (
            <ReviewsList
              isLoading={!!isReviewsLoading}
              reviews={reviews}
              error={error}
              onLeaveReviewClick={onLeaveReview}
              leaveReviewLabel={t("writeReview")}
              noReviewsLabel={t("noReviews")}
              reviewLabel={t("review", { count: reviews?.totalItems })}
              showMoreReviewsLabel={t("showMoreReviews")}
              contextMenu={commentContextMenu}
              onShowMore={onShowMore}
              hasMoreReviews={hasMoreReviews}
            />
          )}
        </div>

        <div className="order-first flex w-full flex-col gap-6 lg:order-0 lg:w-87.5 lg:shrink-0 lg:gap-8">
          {coverUrl && (
            <img
              src={coverUrl}
              alt={productOrPublication.title}
              className="h-75 w-full rounded-lg border border-gray-300 object-cover"
            />
          )}
          <GameInfo
            storeId={storeId}
            productOrPublication={productOrPublication}
            developers={gameFields.developers}
            supportedPlatforms={supportedOSes}
            price={gameFields.price}
            releaseDate={gameFields.officialReleaseDate}
            publisherLabel={t("publisher")}
            developerLabel={t("developer")}
            versionLabel={t("version")}
            osLabel={t("os")}
            ratingLabel={t("rating")}
            naLabel={t("common:na")}
            noRatingsLabel={t("noRatings")}
            releaseDateLabel={t("releaseDate")}
            lastUpdatedLabel={t("lastUpdated")}
            priceLabel={t("price")}
          />
          <GameDetails t={t} fields={gameFields} />
          {gameFields.uri && <StoreLink to={gameFields.uri} label={t("common:officialSite")} className="capitalize" />}
          {gameFields.eula && <EulaButton text={t("eula")} onClick={() => setIsEulaOpen(true)} />}
          {isEulaOpen && (
            <TextModal
              title={t("eula")}
              text={gameFields.eula}
              confirmLabel={t("buttons:ok")}
              onConfirm={() => setIsEulaOpen(false)}
            />
          )}
        </div>
      </>
    )
  },
)
