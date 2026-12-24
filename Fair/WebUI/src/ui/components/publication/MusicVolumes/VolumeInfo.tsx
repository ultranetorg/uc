import { memo } from "react"
import { TFunction } from "i18next"
import { sum } from "lodash"

import { MusicVolume } from "types"
import { buildFileUrl, formatTime } from "utils"

import { TrackList } from "./TrackList"

type VolumeInfoProps = {
  t: TFunction
  volume: MusicVolume
  showVolumeInfo?: boolean
}

export const VolumeInfo = memo(({ t, volume, showVolumeInfo }: VolumeInfoProps) => {
  const coverSrc = buildFileUrl(volume.cover)
  const durations = volume.tracks.flatMap(x => x.duration ?? [])

  return (
    <div className="flex flex-col gap-4">
      {(coverSrc || showVolumeInfo) && (
        <div className="flex flex-col gap-4 @lg:flex-row">
          {coverSrc && (
            <img
              src={coverSrc}
              alt={volume.title}
              className="aspect-square w-full max-w-48 shrink-0 rounded object-cover @lg:w-32"
            />
          )}
          {showVolumeInfo && (
            <div className="flex min-w-0 flex-col gap-1">
              <span className="text-base leading-6 font-medium wrap-break-word">{volume.title}</span>
              {durations.length > 0 && (
                <span className="text-2xs leading-4 text-gray-500">{formatTime(t, sum(durations))}</span>
              )}
            </div>
          )}
        </div>
      )}
      <TrackList tracks={volume.tracks} />
    </div>
  )
})
