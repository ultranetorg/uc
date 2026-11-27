import { Fragment, memo, useEffect, useMemo, useState } from "react"
import { twMerge } from "tailwind-merge"
import { Link } from "react-router-dom"

import { SvgStarXxs } from "assets"
import { DownloadSource, GameParty, ProductDetails, PublicationDetails } from "types"
import { DropdownSecondary, LinkFullscreen } from "ui/components"
import {
  formatDate,
  formatAverageRating,
  formatSupportedPlatforms,
  formatUiLanguages,
  getValue,
  nameEq,
  routes,
} from "utils"

import { AuthorImageTitle, DownloadLinks } from "./SoftwareInfo/components"

const LABEL_CLASSNAME = "leading-4 text-gray-500 text-2xs"
const VALUE_CLASSNAME = "overflow-hidden text-ellipsis whitespace-nowrap text-2sm font-medium leading-5"

export interface GameDownload {
  source: DownloadSource
  link: string
}

export type GameInfoProps = {
  storeId: string
  productOrPublication: ProductDetails | PublicationDetails
  languages?: string[]
  supportedPlatforms?: string[]
  price?: string
  developers: GameParty[]
  gameDownloads?: GameDownload[]
  publisherLabel: string
  developerLabel: string
  versionLabel: string
  osLabel: string
  ratingLabel: string
  naLabel: string
  noRatingsLabel: string
  lastUpdatedLabel: string
  priceLabel: string
  languagesLabel: string
  downloadFromRdnLabel: string
  downloadFromTorrentLabel: string
  downloadFromIpfsLabel: string
  downloadFromWebLabel: string
  onVersionChange: (version?: string) => void
}

export const GameInfo = memo(
  ({
    storeId,
    productOrPublication,
    supportedPlatforms,
    price,
    languages,
    developers,
    gameDownloads,
    publisherLabel,
    developerLabel,
    versionLabel,
    osLabel,
    ratingLabel,
    naLabel,
    noRatingsLabel,
    lastUpdatedLabel,
    priceLabel,
    languagesLabel,
    downloadFromRdnLabel,
    downloadFromTorrentLabel,
    downloadFromIpfsLabel,
    downloadFromWebLabel,
    onVersionChange,
  }: GameInfoProps) => {
    const [selectedVersion, setSelectedVersion] = useState<string | undefined>()

    const fields = productOrPublication.fields

    const versions = useMemo(() => {
      const releases = (fields ?? []).filter(x => nameEq(x.name, "release"))
      const collected: string[] = []
      for (const r of releases) {
        const v = getValue(r.children, "version")
        if (v) collected.push(String(v))
      }
      const unique = Array.from(new Set(collected)).filter(Boolean)
      return unique
    }, [fields])

    const versionItems = useMemo(() => versions.map(v => ({ value: v, label: v })), [versions])

    const links = useMemo(() => {
      const ipfs = gameDownloads?.filter(x => x.source === "ipfs").map(x => x.link.trim()) ?? []
      const rdn = gameDownloads?.filter(x => x.source === "rdn").map(x => x.link.trim()) ?? []
      const torrent = gameDownloads?.filter(x => x.source === "torrent").map(x => x.link.trim()) ?? []
      const web = gameDownloads?.filter(x => x.source === "web").map(x => x.link.trim()) ?? []

      if (!ipfs.length && !rdn.length && !torrent.length && !web.length) return undefined

      return {
        ipfs,
        rdn,
        torrent,
        web,
      }
    }, [gameDownloads])

    useEffect(() => {
      if (!versions.length) {
        setSelectedVersion(undefined)
      } else {
        setSelectedVersion(prev => (prev && versions.includes(prev) ? prev : versions[0]))
      }
      onVersionChange(selectedVersion)
    }, [onVersionChange, selectedVersion, versions])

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

        {versions.length > 0 && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{versionLabel}</span>
            <DropdownSecondary
              isMulti={false}
              className="w-full"
              controlled={true}
              size="medium"
              items={versionItems}
              value={selectedVersion ?? versions[0]}
              onChange={x => setSelectedVersion(x.value!)}
            />
          </div>
        )}

        {supportedPlatforms && supportedPlatforms.length > 0 && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{osLabel}</span>
            <span className={VALUE_CLASSNAME}>{formatSupportedPlatforms(supportedPlatforms)}</span>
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

        <div className="flex flex-col gap-2">
          <span className={LABEL_CLASSNAME}>{lastUpdatedLabel}</span>
          <span className={VALUE_CLASSNAME}>{formatDate(productOrPublication.updated)}</span>
        </div>

        {languages && languages.length > 0 && (
          <div className="flex flex-col gap-2">
            <span className={LABEL_CLASSNAME}>{languagesLabel}</span>
            <span className="text-2sm leading-5 font-medium">{formatUiLanguages(languages)}</span>
          </div>
        )}

        {links && (
          <div className="flex flex-col gap-4">
            <DownloadLinks links={links.rdn} label={downloadFromRdnLabel} />
            <DownloadLinks links={links.torrent} label={downloadFromTorrentLabel} />
            <DownloadLinks links={links.ipfs} label={downloadFromIpfsLabel} />
            <DownloadLinks links={links.web} label={downloadFromWebLabel} />
          </div>
        )}
      </div>
    )
  },
)
