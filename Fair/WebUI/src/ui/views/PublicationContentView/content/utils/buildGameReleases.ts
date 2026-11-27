import { TFunction } from "i18next"

import { GameRelease } from "types"
import { SystemRequirementsTab } from "ui/components/publication"

import { buildSections } from "./buildSystemRequirements"

export const buildGameReleases = (t: TFunction, releases: GameRelease[]): SystemRequirementsTab[] =>
  releases.map<SystemRequirementsTab>((x, i) => {
    const sameName = releases.filter(y => y.name === x.name)

    return {
      key: String(i),
      label: sameName.length > 1 ? `${x.name} (${sameName.indexOf(x) + 1})` : x.name,
      sections: buildSections(t, x.requirements),
    }
  })
