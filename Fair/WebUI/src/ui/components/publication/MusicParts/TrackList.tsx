import { memo, useMemo } from "react"
import { sortBy } from "lodash"

import { MusicTrack } from "types"

import { formatCredits, formatTrackDuration } from "./utils"

export type TrackListProps = {
  tracks: MusicTrack[]
}

export const TrackList = memo(({ tracks }: TrackListProps) => {
  const sortedTracks = useMemo(() => sortBy(tracks, x => x.number ?? 0), [tracks])

  if (sortedTracks.length === 0) return null

  return (
    <table className="w-full text-left text-2sm leading-5">
      <tbody>
        {sortedTracks.map((x, i) => {
          const credits = formatCredits(x.credits)

          return (
            <tr key={i} className="not-first:border-t not-first:border-gray-300">
              <td className="w-8 py-1.5 pr-3 align-top text-gray-500 tabular-nums">{x.number}</td>
              <td className="py-1.5 pr-4 align-top">
                <div className="flex min-w-0 flex-col gap-1">
                  <span className="wrap-break-word">{x.title}</span>
                  {credits && <span className="text-2xs leading-4 text-gray-500">{credits}</span>}
                </div>
              </td>
              <td className="py-1.5 text-right align-top whitespace-nowrap text-gray-500 tabular-nums">
                {x.duration !== undefined ? formatTrackDuration(x.duration) : ""}
              </td>
            </tr>
          )
        })}
      </tbody>
    </table>
  )
})
