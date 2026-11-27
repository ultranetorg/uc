import { uniq } from "lodash"

import { Description, FieldValue, GameFields, GameLocalization, GameParty, GameRelease } from "types"
import { getValue, nameEq, pickByBrowserLanguage } from "utils"

import { getDistributives, getRequirements } from "./getReleases"
import { getDescriptions, getUrlFrom } from "./utils"

const toText = (value: unknown): string | undefined => {
  const text = value === undefined || value === null ? undefined : String(value).trim()
  return text ? text : undefined
}

const getNodes = (fields: FieldValue[] | undefined, name: string): FieldValue[] =>
  (fields ?? []).filter(x => nameEq(x.name, name))

const getTexts = (fields: FieldValue[] | undefined, name: string): string[] =>
  uniq(getNodes(fields, name).flatMap(x => toText(x.value) ?? []))

const getLanguages = (fields: FieldValue[] | undefined, name: string): string[] =>
  uniq(getTexts(fields, name).map(x => x.toLocaleUpperCase()))

const getLocalized = (nodes: FieldValue[]): Description[] =>
  nodes.flatMap(x => {
    const language = toText(getValue(x.children, "language"))
    const text = toText(getValue(x.children, "value"))
    return language && text ? [{ language: language.toLocaleUpperCase(), text }] : []
  })

const getParties = (fields: FieldValue[], name: string): GameParty[] =>
  getNodes(fields, name).flatMap(x => {
    const partyName = toText(getValue(x.children, "name"))
    return partyName ? [{ name: partyName, uri: getUrlFrom(x.children ?? [], "uri") }] : []
  })

const getLocalization = (fields: FieldValue[]): GameLocalization | undefined => {
  const children = getNodes(fields, "localization").flatMap(x => x.children ?? [])
  const localization = {
    interface: getLanguages(children, "interface"),
    audio: getLanguages(children, "audio"),
    subtitle: getLanguages(children, "subtitle"),
  }
  return localization.interface.length || localization.audio.length || localization.subtitle.length
    ? localization
    : undefined
}

export const getGameTitle = (fields: FieldValue[] | undefined): string | undefined =>
  pickByBrowserLanguage(getLocalized(getNodes(fields, "title")))?.text

export const getGameFields = (fields: FieldValue[]): GameFields => {
  const players = getValue<number>(fields, "players")

  return {
    descriptions: getDescriptions(fields) ?? [],
    genres: getTexts(fields, "genre"),
    modes: getTexts(fields, "mode"),
    players: typeof players === "number" ? players : undefined,
    inputs: getTexts(fields, "input"),
    localization: getLocalization(fields),
    ageRatings: getNodes(fields, "age-rating").flatMap(x => {
      const authority = toText(getValue(x.children, "authority"))
      const value = toText(getValue(x.children, "value"))
      return authority && value ? [{ authority, value }] : []
    }),
    licenseType: toText(getValue(fields, "license-type")),
    licensingDetailsUrl: getUrlFrom(fields, "licensing-details-url"),
    developers: getParties(fields, "developer"),
    coverId: toText(getValue(fields, "cover")),
  }
}

export const getGameReleases = (fields: FieldValue[]): GameRelease[] =>
  getNodes(fields, "release").flatMap(x => {
    const name = toText(x.value)
    if (!name) return []

    const children = x.children ?? []

    const requirementsNode = getNodes(children, "requirements")[0]

    return [
      {
        name,
        version: toText(getValue(children, "version")),
        requirements: getRequirements(requirementsNode?.children ?? [], name),
        distributives: getDistributives(getNodes(children, "distributive")),
      },
    ] satisfies GameRelease[]
  })
