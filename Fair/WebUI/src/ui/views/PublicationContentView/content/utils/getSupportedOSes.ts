import { Release } from "types"
import { formatSupportedPlatforms } from "utils"

export const getSupportedOSes = (releases?: Release[]): string | undefined =>
  releases !== undefined && releases.length
    ? formatSupportedPlatforms([...new Set(releases.map(release => release.name))])
    : undefined
