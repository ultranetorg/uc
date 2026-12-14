import { TFunction } from "i18next"
import { uniq } from "lodash"
import { memo } from "react"

import { SvgCheckXs } from "assets"
import { Localization } from "types"
import { formatLanguageByCode } from "utils"

import { LABEL_CLASSNAME } from "./styles"

type LanguagesTableProps = {
  t: TFunction
  localization: Localization
}

export const LanguagesTable = memo(({ t, localization }: LanguagesTableProps) => {
  const languages = uniq([...localization.interface, ...(localization.audio ?? []), ...(localization.subtitle ?? [])])
  const columns = [
    { key: "interface", label: t("interface"), values: localization.interface },
    { key: "audio", label: t("audio"), values: localization.audio },
    { key: "subtitles", label: t("subtitles"), values: localization.subtitle },
  ]

  const baseLanguage = (language: string) => language.split(/[-_]/)[0]
  const languageName = (language: string) =>
    formatLanguageByCode(
      languages.filter(x => baseLanguage(x) === baseLanguage(language)).length > 1 ? language : baseLanguage(language),
    )

  return (
    <div className="flex flex-col gap-2">
      <span className={LABEL_CLASSNAME}>{t("languages")}</span>
      <div className="overflow-x-auto rounded-lg border border-gray-300 bg-white">
        <table className="w-full text-left text-xs leading-4">
          <thead className="bg-gray-200 font-medium">
            <tr>
              <th className="p-2 font-medium" />
              {columns.map(x => (
                <th key={x.key} className="p-2 text-center font-medium">
                  {x.label}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-300">
            {languages.map(language => (
              <tr key={language}>
                <td className="p-2">{languageName(language)}</td>
                {columns.map(x => (
                  <td key={x.key} className="p-2 text-center" aria-label={x.label}>
                    {x.values?.includes(language) && <SvgCheckXs className="mx-auto stroke-gray-800" />}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  )
})
