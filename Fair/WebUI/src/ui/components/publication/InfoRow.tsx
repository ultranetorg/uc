import { memo, ReactNode } from "react"
import { twMerge } from "tailwind-merge"

export type InfoRowProps = {
  label: string
  /** Vertically centers the label relative to the value, e.g. for a value with an avatar */
  isCentered?: boolean
  valueClassName?: string
  children: ReactNode
}

/** A "Label: value" row with the label in a fixed-width column on the left and the value next to it */
export const InfoRow = memo(({ label, isCentered, valueClassName, children }: InfoRowProps) => (
  <div className={twMerge("flex gap-3 py-1 sm:gap-6", isCentered && "items-center")}>
    <span className="w-18 shrink-0 text-2xs leading-4 font-medium sm:w-26">{label}:</span>
    <div className={twMerge("min-w-0 flex-1 text-2sm leading-5 wrap-break-word", valueClassName)}>{children}</div>
  </div>
))
