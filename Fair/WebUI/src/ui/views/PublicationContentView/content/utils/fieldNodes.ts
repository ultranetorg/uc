import { uniq } from "lodash"

import { Description, FieldValue, GameAgeRating } from "types"
import { getValue, nameEq } from "utils"

export const toText = (value: unknown): string | undefined => {
  const text = value === undefined || value === null ? undefined : String(value).trim()
  return text ? text : undefined
}

export const getNodes = (fields: FieldValue[] | undefined, name: string): FieldValue[] =>
  (fields ?? []).filter(x => nameEq(x.name, name))

export const getTexts = (fields: FieldValue[] | undefined, name: string): string[] =>
  uniq(getNodes(fields, name).flatMap(x => toText(x.value) ?? []))

export const getNumber = (fields: FieldValue[] | undefined, name: string): number | undefined => {
  const value = getValue<unknown>(fields, name)
  return typeof value === "number" ? value : undefined
}

export const getLocalized = (nodes: FieldValue[]): Description[] =>
  nodes.flatMap(x => {
    const language = toText(getValue(x.children, "language"))
    const text = toText(getValue(x.children, "value"))
    return language && text ? [{ language: language.toLocaleUpperCase(), text }] : []
  })

export const getAgeRatings = (fields: FieldValue[]): GameAgeRating[] =>
  getNodes(fields, "age-rating").flatMap(x => {
    const authority = toText(getValue(x.children, "authority"))
    const value = toText(getValue(x.children, "value"))
    return authority && value ? [{ authority, value }] : []
  })
