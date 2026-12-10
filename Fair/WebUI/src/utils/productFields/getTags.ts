import { uniq } from "lodash"

import { FieldValue } from "types"

export const getTags = (fields: FieldValue[]): string[] | undefined => {
  const tags = fields
    .filter(x => x.name.toLocaleLowerCase() === "tags")
    .flatMap<string>(x => x.value as string)
    .join(" ")
    .split(/[,;\s]+/g)
    .map(x => x.trim())
    .filter(Boolean)
    .map(x => x.toLocaleLowerCase())
  const uniqTags = uniq(tags)
  return uniqTags.length > 0 ? uniqTags : undefined
}
