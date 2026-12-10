import { Description, FieldValue } from "types"

export const nameEq = (name: string, expected: string) => name.toLowerCase() === expected

export const getValue = <TValue = string>(fields: FieldValue[] | undefined, name: string): TValue | undefined => {
  return fields?.find(x => nameEq(x.name, name))?.value as TValue | undefined
}

export const getChildren = (fields: FieldValue[], name: string): FieldValue[] =>
  fields.find(x => nameEq(x.name, name))?.children ?? []

const getText = (fields: FieldValue[] | undefined, name: string): string | undefined =>
  getValue(fields, name)?.trim() || undefined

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
