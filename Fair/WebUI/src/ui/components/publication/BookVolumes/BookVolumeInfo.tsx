import { memo } from "react"
import { TFunction } from "i18next"

import { BookVolume } from "types"
import { buildFileUrl, formatTime, pickByBrowserLanguage } from "utils"

import { formatCredits } from "../MusicVolumes/utils"

import { formatBookTitle, getVolumeDuration } from "./utils"

type BookVolumeInfoProps = {
  t: TFunction
  volume: BookVolume
  originalLanguage?: string
}

export const BookVolumeInfo = memo(({ t, volume, originalLanguage }: BookVolumeInfoProps) => {
  const coverSrc = buildFileUrl(volume.cover)
  const credits = formatCredits(volume.credits)
  const description = pickByBrowserLanguage(volume.descriptions)?.text
  const duration = getVolumeDuration(volume)

  const details = [
    volume.pages !== undefined && `${t("pages")}: ${volume.pages}`,
    duration !== undefined && formatTime(t, duration),
    volume.isbn && `${t("isbn")}: ${volume.isbn}`,
  ].filter(Boolean)

  return (
    <div className="flex flex-col gap-4 @lg:flex-row">
      {coverSrc && (
        <img
          src={coverSrc}
          alt={volume.title}
          className="aspect-2/3 w-full max-w-48 shrink-0 self-start rounded object-cover @lg:w-32"
        />
      )}
      <div className="flex min-w-0 flex-col gap-1">
        <span className="text-base leading-6 font-medium wrap-break-word">
          {formatBookTitle(volume, originalLanguage)}
        </span>
        {details.map((x, i) => (
          <span key={i} className="text-2xs leading-4 whitespace-pre-line text-gray-500">
            {x}
          </span>
        ))}
        {credits && <span className="text-2xs leading-4 text-gray-500">{credits}</span>}
        {description && <p className="mt-1 text-2sm leading-5 wrap-break-word whitespace-pre-line">{description}</p>}
      </div>
    </div>
  )
})
