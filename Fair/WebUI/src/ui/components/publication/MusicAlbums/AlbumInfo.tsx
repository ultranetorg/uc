import { memo } from "react"
import { TFunction } from "i18next"
import { sum } from "lodash"

import { MusicAlbum } from "types"
import { buildFileUrl, formatTime } from "utils"

import { TrackList } from "./TrackList"
import { formatCredits } from "./utils"

type AlbumInfoProps = {
  t: TFunction
  album: MusicAlbum
  showAlbumInfo?: boolean
}

export const AlbumInfo = memo(({ t, album, showAlbumInfo }: AlbumInfoProps) => {
  const coverSrc = buildFileUrl(album.cover)
  const credits = formatCredits(album.credits)
  const durations = album.tracks.flatMap(x => x.duration ?? [])

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-col gap-4 @lg:flex-row">
        {coverSrc && (
          <img
            src={coverSrc}
            alt={album.title}
            className="aspect-square w-full max-w-48 shrink-0 rounded object-cover @lg:w-32"
          />
        )}
        <div className="flex min-w-0 flex-col gap-1">
          {showAlbumInfo && (
            <>
              <span className="text-base leading-6 font-medium wrap-break-word">{album.title}</span>
              {durations.length > 0 && (
                <span className="text-2xs leading-4 text-gray-500">{formatTime(t, sum(durations))}</span>
              )}
            </>
          )}
          {credits && <span className="text-2sm leading-5">{credits}</span>}
        </div>
      </div>
      <TrackList t={t} tracks={album.tracks} />
    </div>
  )
})
