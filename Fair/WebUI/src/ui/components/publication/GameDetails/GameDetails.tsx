import { memo } from "react"
import { TFunction } from "i18next"
import { Link } from "react-router-dom"

import { SvgBoxArrowUpRight } from "assets"
import { GameFields } from "types"

import { LanguagesTable } from "./LanguagesTable"
import { Row } from "./Row"

export type GameDetailsProps = {
  t: TFunction
  fields: GameFields
}

export const GameDetails = memo(({ t, fields }: GameDetailsProps) => {
  const na = <span className="text-gray-500">{t("common:na")}</span>
  const list = (values: string[]) => (values.length > 0 ? values.join(", ") : na)

  const { localization } = fields

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <div className="flex flex-col gap-4">
        <Row label={t("genre")}>{list(fields.genres)}</Row>
        <Row label={t("mode")}>{list(fields.modes)}</Row>
        {fields.players !== undefined && <Row label={t("maxPlayers")}>{fields.players}</Row>}
        {fields.inputs.length > 0 && <Row label={t("input")}>{list(fields.inputs)}</Row>}
        {localization && <LanguagesTable t={t} localization={localization} />}
        {fields.ageRatings.length > 0 && (
          <Row label={t("ageRating")}>{fields.ageRatings.map(x => `${x.authority}: ${x.value}`).join(", ")}</Row>
        )}
        <Row label={t("licenseType")}>
          {fields.licenseType && fields.licensingDetailsUrl ? (
            <Link
              to={fields.licensingDetailsUrl}
              target="_blank"
              title={fields.licensingDetailsUrl}
              className="flex w-fit items-center gap-1 hover:font-semibold"
            >
              {fields.licenseType} <SvgBoxArrowUpRight className="fill-gray-800" />
            </Link>
          ) : (
            (fields.licenseType ?? na)
          )}
        </Row>
      </div>
    </div>
  )
})
