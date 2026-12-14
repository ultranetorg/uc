import { compact } from "lodash"

import { Description, FieldValue } from "types"
import { ensureHttp, isValidUrl } from "utils"

export const getAllChildren = (fields: FieldValue[], name: string): FieldValue[] =>
  fields.filter(x => nameEq(x.name, name)).flatMap(x => x.children ?? [])

export const getChildren = (fields: FieldValue[], name: string): FieldValue[] =>
  fields.find(x => nameEq(x.name, name))?.children ?? []

export const getDescriptions = (
  fields: FieldValue[],
  name: "description-minimal" | "description-maximal",
): Description[] => {
  const descriptions = fields
    .filter(x => nameEq(x.name, name))
    .flatMap<Description>(x => {
      const language = getText(x.children, "language")?.toUpperCase()
      const text = getText(x.children, "value")
      return language && text ? [{ language, text }] : []
    })

  return [...new Map(descriptions.map(x => [x.language, x])).values()]
}

export const getText = (fields: FieldValue[] | undefined, name: string): string | undefined =>
  getValue(fields, name)?.trim() || undefined

export const getTexts = (fields: FieldValue[], name: string): string[] =>
  compact(fields.filter(x => nameEq(x.name, name)).map(x => (x.value as string | undefined)?.trim()))

export const getUrl = (fields: FieldValue[], name: string): string | undefined => {
  const url = getText(fields, name)
  return url && isValidUrl(url) ? ensureHttp(url) : undefined
}

export const getValue = <TValue = string>(fields: FieldValue[] | undefined, name: string): TValue | undefined => {
  return fields?.find(x => nameEq(x.name, name))?.value as TValue | undefined
}

export const nameEq = (name: string, expected: string) => name.toLowerCase() === expected
