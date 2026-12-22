import { Fragment, memo, useMemo } from "react"
import { TFunction } from "i18next"
import { sortBy, uniq } from "lodash"

import { MusicTrack } from "types"
import { buildFileUrl } from "utils"

import { formatCredits, formatTrackDuration } from "./utils"

export type TrackListProps = {
  t: TFunction
  tracks: MusicTrack[]
}

export const TrackList = memo(({ t, tracks }: TrackListProps) => {
  const sortedTracks = useMemo(() => sortBy(tracks, [x => x.disc ?? 0, x => x.number ?? 0]), [tracks])
  const discs = useMemo(() => uniq(sortedTracks.map(x => x.disc)), [sortedTracks])

  if (sortedTracks.length === 0) return null

  return (
    <table className="w-full text-left text-2sm leading-5">
      <tbody>
        {discs.map(disc => (
          <Fragment key={disc ?? -1}>
            {discs.length > 1 && disc !== undefined && (
              <tr>
                <td colSpan={3} className="pt-3 pb-1 text-2xs leading-4 font-medium text-gray-500">
                  {t("disc", { number: disc })}
                </td>
              </tr>
            )}
            {sortedTracks
              .filter(x => x.disc === disc)
              .map((x, i) => {
                const credits = formatCredits(x.credits)
                const previewSrc = buildFileUrl(x.preview)

                return (
                  <tr key={i} className="not-first:border-t not-first:border-gray-300">
                    <td className="w-8 py-1.5 pr-3 align-top text-gray-500 tabular-nums">{x.number}</td>
                    <td className="py-1.5 pr-4 align-top">
                      <div className="flex min-w-0 flex-col gap-1">
                        <span className="wrap-break-word">{x.title}</span>
                        {credits && <span className="text-2xs leading-4 text-gray-500">{credits}</span>}
                        {previewSrc && (
                          <audio controls={true} preload="none" src={previewSrc} className="h-8 w-full max-w-72" />
                        )}
                      </div>
                    </td>
                    <td className="py-1.5 text-right align-top whitespace-nowrap text-gray-500 tabular-nums">
                      {x.duration !== undefined ? formatTrackDuration(x.duration) : ""}
                    </td>
                  </tr>
                )
              })}
          </Fragment>
        ))}
      </tbody>
    </table>
  )
})
