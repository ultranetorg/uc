import { memo, ReactNode } from "react"
import { twMerge } from "tailwind-merge"

export interface InfoRowProps {
  label: string
  isCentered?: boolean
  labelClassName?: string
  valueClassName?: string
  children: ReactNode
}

export const InfoRow = memo(({ label, isCentered, labelClassName, valueClassName, children }: InfoRowProps) => (
  <div className={twMerge("flex gap-3 py-1 sm:gap-6", isCentered && "items-center")}>
    <span className={twMerge("w-18 shrink-0 text-2xs leading-4 font-medium sm:w-26", labelClassName)}>{label}:</span>
    <div className={twMerge("min-w-0 flex-1 text-2sm leading-5 wrap-break-word", valueClassName)}>{children}</div>
  </div>
))
