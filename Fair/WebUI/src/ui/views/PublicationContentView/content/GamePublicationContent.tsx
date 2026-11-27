import { memo, useCallback, useMemo, useState } from "react"
import { uniq } from "lodash"
import { Trans } from "react-i18next"

import { SvgImageSlash4Xl } from "assets"
import { CommentContextMenuProps, Slider, TextModal } from "ui/components"
import {
  Description,
  EulaButton,
  GameDetails,
  GameDownload,
  GameInfo,
  StoreLink,
  SystemRequirementsTabs,
} from "ui/components/publication"
import { CommentContextThreeDotsMenu, ReviewsList } from "ui/components/specific"
import { buildFileUrl, pickByBrowserLanguage } from "utils"

import { ContentProps } from "../types"

import { buildGameReleases, buildMediaItems, getGameFields, getGameReleases, getValueFrom, getUrlFrom } from "./utils"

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
    const [version, setVersion] = useState<string | undefined>()
    const [selectedRelease, setSelectedRelease] = useState<{ version?: string; key: string } | undefined>()

    const fields = productOrPublication.fields

    const gameFields = useMemo(() => getGameFields(fields), [fields])

    const releases = useMemo(() => getGameReleases(fields), [fields])

    const eulaText = useMemo(() => getValueFrom(fields, "eula"), [fields])

    const sliderItems = useMemo(() => buildMediaItems(fields), [fields])

    const officialSite = useMemo(() => getUrlFrom(fields, "uri"), [fields])

    const supportedPlatforms = useMemo(() => {
      const platforms = uniq(releases.map(x => x.name))
      return platforms.length > 0 ? platforms : undefined
    }, [releases])

    const versions = useMemo(() => uniq(releases.flatMap(x => x.version ?? [])), [releases])

    const activeVersion = version ?? versions[0]

    const versionReleases = useMemo(
      () => (activeVersion === undefined ? releases : releases.filter(x => x.version === activeVersion)),
      [activeVersion, releases],
    )

    const releaseTabs = useMemo(() => buildGameReleases(t, versionReleases), [t, versionReleases])

    const activeRelease =
      selectedRelease?.version === activeVersion && releaseTabs.some(x => x.key === selectedRelease.key)
        ? selectedRelease.key
        : releaseTabs[0]?.key

    const downloads = useMemo<GameDownload[] | undefined>(() => {
      const sources = versionReleases[Number(activeRelease)]?.distributives.flatMap(x => x.sources)
      return sources && sources.length > 0 ? sources.map(x => ({ link: x.uri, source: x.source })) : undefined
    }, [activeRelease, versionReleases])

    const information = useMemo(() => {
      const description = pickByBrowserLanguage(gameFields.descriptions)
      return description ? [description] : undefined
    }, [gameFields.descriptions])

    const coverUrl = useMemo(() => buildFileUrl(gameFields.coverId), [gameFields.coverId])

    const handleVersionChange = useCallback((version?: string) => setVersion(version), [])

    const handleReleaseChange = useCallback(
      (key: string) => setSelectedRelease({ version: activeVersion, key }),
      [activeVersion],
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
          {information && (
            <Description
              key={information[0].language}
              descriptions={information}
              showMoreLabel={t("showMore")}
              showLessLabel={t("showLess")}
              descriptionLabel={t("information")}
            />
          )}
          {(releaseTabs.length > 1 || releaseTabs.some(x => x.sections.length > 0)) && (
            <SystemRequirementsTabs
              label={t("systemRequirements")}
              tabs={releaseTabs}
              activeTab={activeRelease}
              onTabChange={handleReleaseChange}
            />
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
              className="w-full rounded-lg border border-gray-300 object-cover"
            />
          )}
          <GameInfo
            storeId={storeId}
            productOrPublication={productOrPublication}
            supportedPlatforms={supportedPlatforms}
            developers={gameFields.developers}
            gameDownloads={downloads}
            publisherLabel={t("publisher")}
            developerLabel={t("developer")}
            versionLabel={t("version")}
            osLabel={t("os")}
            ratingLabel={t("rating")}
            naLabel={t("common:na")}
            noRatingsLabel={t("noRatings")}
            lastUpdatedLabel={t("lastUpdated")}
            priceLabel={t("price")}
            languagesLabel={t("languages")}
            downloadFromRdnLabel={t("downloadFromRdn")}
            downloadFromTorrentLabel={t("downloadFromTorrent")}
            downloadFromIpfsLabel={t("downloadFromIpfs")}
            downloadFromWebLabel={t("downloadFromWeb")}
            onVersionChange={handleVersionChange}
          />
          <GameDetails t={t} fields={gameFields} />
          {officialSite && <StoreLink to={officialSite} label={t("common:officialSite")} className="capitalize" />}
          {eulaText && <EulaButton label={t("eula")} onClick={() => setIsEulaOpen(true)} />}
          {isEulaOpen && (
            <TextModal
              title={t("eula")}
              text={eulaText!}
              confirmLabel={t("buttons:ok")}
              onConfirm={() => setIsEulaOpen(false)}
            />
          )}
        </div>
      </>
    )
  },
)
