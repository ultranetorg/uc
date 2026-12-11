import { Fragment, memo } from "react"
import { twMerge } from "tailwind-merge"

import { Link } from "react-router-dom"
import { SvgStarXxs } from "assets"
import { Developer, ProductDetails, PublicationDetails } from "types"
import { LinkFullscreen } from "ui/components"
import { formatDateInSecs, formatAverageRating, routes, formatDate } from "utils"

import { AuthorImageTitle } from "./components"

const LABEL_CLASSNAME = "leading-4 text-gray-500 text-2xs"
const VALUE_CLASSNAME = "overflow-hidden text-ellipsis whitespace-nowrap text-2sm font-medium leading-5"

export type GameInfoProps = {
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  developers: Developer[]
  languages?: string[]
  supportedPlatforms?: string
  price?: string
  releaseDate?: Date
  publisherLabel: string
  developerLabel: string
  versionLabel: string
  osLabel: string
  ratingLabel: string
  naLabel: string
  noRatingsLabel: string
  releaseDateLabel: string
  lastUpdatedLabel: string
  priceLabel: string
}

export const GameInfo = memo(
  ({
    storeId,
    productOrPublication,
    developers,
    supportedPlatforms,
    price,
    releaseDate,
    publisherLabel,
    developerLabel,
    osLabel,
    ratingLabel,
    naLabel,
    noRatingsLabel,
    releaseDateLabel,
    lastUpdatedLabel,
    priceLabel,
  }: GameInfoProps) => (
    <div className="flex flex-col gap-6 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <div className="flex flex-col gap-2">
        <span className={LABEL_CLASSNAME}>{publisherLabel}</span>
        <LinkFullscreen to={routes.publisher(storeId, productOrPublication.authorId)}>
          <AuthorImageTitle title={productOrPublication.authorTitle} authorFileId={productOrPublication.authorLogoId} />
        </LinkFullscreen>
      </div>

      <div className="flex flex-col gap-2">
        <span className={LABEL_CLASSNAME}>{developerLabel}</span>
        <span className="text-2sm leading-5 font-medium wrap-break-word">
          {developers.length > 0
            ? developers.map((x, i) => (
                <Fragment key={x.name + i}>
                  {i > 0 && ", "}
                  {x.uri ? (
                    <Link to={x.uri} target="_blank" title={x.uri} className="hover:underline">
                      {x.name}
                    </Link>
                  ) : (
                    x.name
                  )}
                </Fragment>
              ))
            : naLabel}
        </span>
      </div>

      {supportedPlatforms && supportedPlatforms.length > 0 && (
        <div className="flex flex-col gap-2">
          <span className={LABEL_CLASSNAME}>{osLabel}</span>
          <span className={VALUE_CLASSNAME}>{supportedPlatforms}</span>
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
    </div>
  ),
)
