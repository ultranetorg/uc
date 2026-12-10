import { memo } from "react"
import { TFunction } from "i18next"
import { Hardware } from "types"
import { HEADER_CLASSNAME } from "./styles"

export type RequirementsSectionProps = {
  name: string
  hardware: Hardware
}

const RequirementsSection = memo(({ name, hardware }: RequirementsSectionProps) => (
  <div className="flex flex-col gap-3 text-2sm leading-4.5">
    <span className="text-gray-500">{name}</span>
    <div className="flex flex-col gap-2">
      {Object.entries(hardware).map(([key, value]) => (
        <div key={key} className="text-gray-900">
          <span className="uppercase">{key}: </span>
          <span>{value}</span>
        </div>
      ))}
    </div>
  </div>
))

export type HardwareRequirementsProps = {
  t: TFunction
  minimal?: Hardware
  recommended?: Hardware
}

export const HardwareRequirements = memo(({ t, minimal, recommended }: HardwareRequirementsProps) => (
  <div className="flex flex-col gap-3">
    <span className={HEADER_CLASSNAME}>{t("labels:hardwareRequirements")}</span>
    <div className="grid grid-cols-1 gap-8 md:grid-cols-2">
      {minimal && <RequirementsSection name={t("labels:minimal")} hardware={minimal} />}
      {recommended && <RequirementsSection name={t("labels:recommended")} hardware={recommended} />}
    </div>
  </div>
))
