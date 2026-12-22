import { groupBy } from "lodash"

import { Credit } from "types"

// "Featured: Test Singer; Composer: A, B"
export const formatCredits = (credits: Credit[] | undefined): string | undefined =>
  credits?.length
    ? Object.entries(groupBy(credits, x => x.type))
        .map(([type, x]) => `${type}: ${x.map(c => c.name).join(", ")}`)
        .join("; ")
    : undefined

// 4:12, 1:02:05
export const formatTrackDuration = (seconds: number): string => {
  const hours = Math.floor(seconds / 3600)
  const minutes = Math.floor((seconds % 3600) / 60)
  const rest = String(seconds % 60).padStart(2, "0")
  return hours > 0 ? `${hours}:${String(minutes).padStart(2, "0")}:${rest}` : `${minutes}:${rest}`
}
