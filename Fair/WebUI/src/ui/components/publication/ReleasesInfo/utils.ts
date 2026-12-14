import { Release } from "types"

export const buildTabKey = (releases: Release[]): string[] => {
  const baseKeys = releases.map(x => x.name.toLowerCase())

  const totals = new Map<string, number>()
  baseKeys.forEach(x => totals.set(x, (totals.get(x) ?? 0) + 1))

  const counters = new Map<string, number>()
  return baseKeys.map(base => {
    const index = (counters.get(base) ?? 0) + 1
    counters.set(base, index)
    return totals.get(base)! > 1 ? `${base}${index}` : base
  })
}
