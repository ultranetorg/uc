import { memo } from "react"
import { TFunction } from "i18next"

import { HEADER_CLASSNAME } from "./styles"

export type SoftwareRequirementsProps = {
  t: TFunction
  requirements: string[]
}

export const SoftwareRequirements = memo(({ t, requirements }: SoftwareRequirementsProps) => (
  <div className="flex flex-col gap-3">
    <span className={HEADER_CLASSNAME}>{t("labels:softwareRequirements")}</span>
    <ul className="list-inside list-disc">
      {requirements.map(x => (
        <li key={x}>{x}</li>
      ))}
    </ul>
  </div>
))
