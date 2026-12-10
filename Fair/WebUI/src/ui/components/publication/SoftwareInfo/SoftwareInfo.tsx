import { memo } from "react"
import { twMerge } from "tailwind-merge"
import { Link } from "react-router-dom"

import { SvgBoxArrowUpRight, SvgStarXxs } from "assets"
import { DownloadSource, ProductDetails, PublicationDetails } from "types"
import { LinkFullscreen } from "ui/components"
import { formatDateInSecs, formatAverageRating, formatLanguagesByCode, routes, formatDate } from "utils"

import { AuthorImageTitle } from "./components"

const LABEL_CLASSNAME = "leading-4 text-gray-500 text-2xs"
const VALUE_CLASSNAME = "overflow-hidden text-ellipsis whitespace-nowrap text-2sm font-medium leading-5"

export interface SoftwareDownload {
  source: DownloadSource
  link: string
}

export type SoftwareInfoProps = {
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  languages?: string[]
  supportedPlatforms?: string
  price?: string
  releaseDate?: Date
  licenseType?: string
  licensingDetailsUrl?: string
  publisherLabel: string
  versionLabel: string
  osLabel: string
  ratingLabel: string
  naLabel: string
  noRatingsLabel: string
  releaseDateLabel: string
  lastUpdatedLabel: string
  licenseTypeLabel: string
  priceLabel: string
  languagesLabel: string
}

export const SoftwareInfo = memo(
  ({
    storeId,
    productOrPublication,
    supportedPlatforms,
    price,
    releaseDate,
    languages,
    licenseType,
    licensingDetailsUrl,
    publisherLabel,
    osLabel,
    ratingLabel,
    naLabel,
    noRatingsLabel,
    releaseDateLabel,
    lastUpdatedLabel,
    licenseTypeLabel,
    priceLabel,
    languagesLabel,
  }: SoftwareInfoProps) => {
    const languagesText = languages ? formatLanguagesByCode(languages) : undefined

    return (
      <div className="flex flex-col gap-6 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
        <div className="flex flex-col gap-2">
          <span className={LABEL_CLASSNAME}>{publisherLabel}</span>
          <LinkFullscreen to={routes.publisher(storeId, productOrPublication.authorId)}>
            <AuthorImageTitle
              title={productOrPublication.authorTitle}
              authorFileId={productOrPublication.authorLogoId}
            />
          </LinkFullscreen>
        </div>

        {supportedPlatforms && supportedPlatforms.length > 0 && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{osLabel}</span>
            <span className={VALUE_CLASSNAME}>{supportedPlatforms}</span>
          </div>
        )}

        {licenseType && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{licenseTypeLabel}</span>
            {licensingDetailsUrl ? (
              <Link
                className={twMerge(VALUE_CLASSNAME, "flex items-center gap-1")}
                to={licensingDetailsUrl}
                title={licensingDetailsUrl}
              >
                {licenseType} <SvgBoxArrowUpRight className="fill-gray-800" />
              </Link>
            ) : (
              <span className={VALUE_CLASSNAME}>{licenseType}</span>
            )}
          </div>
        )}

        {"rating" in productOrPublication && productOrPublication.rating !== undefined && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{ratingLabel}</span>
            <div
              className={twMerge(VALUE_CLASSNAME, "flex items-center gap-1")}
              title={formatAverageRating(productOrPublication.rating)}
            >
              {productOrPublication.rating > 0 ? (
                <>
                  {formatAverageRating(productOrPublication.rating)} <SvgStarXxs className="fill-favorite" />
                </>
              ) : (
                <span title={noRatingsLabel}>{naLabel}</span>
              )}
            </div>
          </div>
        )}

        {price && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{priceLabel}</span>
            <span className={VALUE_CLASSNAME}>{price}</span>
          </div>
        )}

        {releaseDate && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{releaseDateLabel}</span>
            <span className={VALUE_CLASSNAME}>{formatDate(releaseDate)}</span>
          </div>
        )}

        <div className="flex flex-col gap-2">
          <span className={LABEL_CLASSNAME}>{lastUpdatedLabel}</span>
          <span className={VALUE_CLASSNAME}>{formatDateInSecs(productOrPublication.updated)}</span>
        </div>

        {languagesText && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{languagesLabel}</span>
            <span className="text-2sm leading-5 font-medium">{languagesText}</span>
          </div>
        )}
      </div>
    )
  },
)
