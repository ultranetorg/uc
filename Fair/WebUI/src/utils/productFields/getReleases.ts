import { Distributive, FieldValue, Hardware, Release } from "types"

import { parseDate } from "../formatUtils"

import { getChildren, getValue, nameEq } from "./productFieldsUtils"

const buildHardware = (fields: FieldValue[]): Hardware | undefined => {
  const hardware: Hardware = {}
  for (const key of ["cpu", "gpu", "npu", "ram", "hdd"] as const) {
    const value = getValue(fields, key)
    if (value !== undefined && value !== null && value !== "") hardware[key] = value
  }
  return Object.keys(hardware).length ? hardware : undefined
}

const getDistributives = (nodes: FieldValue[]): Distributive[] =>
  nodes
    .filter(x => nameEq(x.name, "distributive"))
    .flatMap<Distributive>(x => {
      const children = x.children ?? []
      const source = getValue(children, "source")
      const distributives = getDistributives(children)
      if (!source && !distributives.length) return []

      return [
        {
          name: (x.value as string) || undefined,
          type: getValue(children, "type") ?? "",
          source,
          distributives: distributives.length ? distributives : undefined,
        },
      ]
    })

const getRequirements = (fields: FieldValue[]): Release["requirements"] => {
  const software = getChildren(fields, "software")
    .filter(x => nameEq(x.name, "name") && !!x.value)
    .map(x => x.value as string)
  const hardware = getChildren(fields, "hardware")

  return {
    software: software.length ? software : undefined,
    hardware: {
      minimal: buildHardware(getChildren(hardware, "minimal")),
      recommended: buildHardware(getChildren(hardware, "recommended")),
    },
  }
}

export const getReleases = (fields: FieldValue[]): Release[] | undefined => {
  const releases = fields
    .filter(x => nameEq(x.name, "release"))
    .flatMap(x => {
      const name = x.value as string
      if (!name) return []

      const children = x.children ?? []

      const version = getValue(children, "version")
      if (!version) return []

      const distributives = getDistributives(children)
      if (!distributives.length) return []

      const date = parseDate(getValue(children, "date"))
      const requirements = getRequirements(getChildren(children, "requirements"))

      return [{ name, date, version, distributives, requirements }] satisfies Release[]
    })

  return releases.length ? releases : undefined
}
