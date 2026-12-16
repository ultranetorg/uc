import { memo } from "react"

import { twMerge } from "tailwind-merge"
import { Distributive } from "types"
import { makeKey } from "utils"

import { DistributiveButton } from "./DistributiveButton/"

export type DistributivesListProps = {
  distributives: Distributive[]
}

export const DistributivesList = memo(({ distributives }: DistributivesListProps) => {
  if (distributives.length === 0) return null

  const isSingle = distributives.length === 1

  return (
    <div
      className={twMerge(
        "gap-2 p-4",
        isSingle ? "flex items-center justify-center" : "grid grid-cols-[repeat(auto-fill,minmax(14rem,1fr))]",
      )}
    >
      {distributives.map((x, i) => (
        <DistributiveButton
          key={makeKey(i, x.name ?? x.type)}
          className={isSingle ? "w-82.5" : undefined}
          distributive={x}
        />
      ))}
    </div>
  )
})
