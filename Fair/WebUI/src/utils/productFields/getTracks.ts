import { FieldValue, Track } from "types"

import { getCredits, getText, getValue, nameEq } from "./commonUtils"

export const getTracks = (fields: FieldValue[]): Track[] =>
  fields
    .filter(x => nameEq(x.name, "track"))
    .flatMap<Track>(x => {
      const title = (x.value as string | undefined)?.trim()
      if (!title) return []

      const children = x.children ?? []

      return [
        {
          title,
          number: getValue<number>(children, "number"),
          duration: getValue<number>(children, "duration"),
          isrc: getText(children, "isrc"),
          credits: getCredits(children),
        },
      ]
    })
