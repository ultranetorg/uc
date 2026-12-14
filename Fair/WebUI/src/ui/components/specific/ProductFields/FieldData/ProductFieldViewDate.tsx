import { memo } from "react"

import { formatDate, parseDate } from "utils"

import { ProductFieldViewProp } from "./types"
import { getAdded, getRemoved } from "./utils"

const formatValue = (value: unknown): string => {
  const date = parseDate(value)
  return date ? formatDate(date) : String(value ?? "")
}

export const ProductFieldViewDate = memo(({ value, oldValue, status }: ProductFieldViewProp) => {
  switch (status) {
    case "added": {
      return getAdded(formatValue(value))
    }
    case "removed": {
      return getRemoved(formatValue(oldValue ?? value))
    }
    case "changed": {
      return (
        <div>
          {getRemoved(formatValue(oldValue ?? value))}
          {getAdded(formatValue(value))}
        </div>
      )
    }
    default: {
      return <div>{formatValue(value)}</div>
    }
  }
})
