import { useMemo, useState } from "react"

import { DropdownTertiary, ShowMoreButton } from "ui/components"
import { Description as DescriptionType } from "types"
import { formatLanguageByCode } from "utils"

const COLLAPSED_TEXT_LENGTH = 80

export type DescriptionProps = {
  descriptions: DescriptionType[]
  descriptionLabel: string
  showMoreLabel: string
  showLessLabel: string
}

export const Description = ({ descriptions, descriptionLabel, showMoreLabel, showLessLabel }: DescriptionProps) => {
  const hasMultipleLanguages = descriptions.length > 1
  const [selectedLanguage, setSelectedLanguage] = useState(descriptions[0].language ?? "en")
  const [expanded, setExpanded] = useState(false)

  const currentText = useMemo(
    () => descriptions.find(d => d.language === selectedLanguage)?.text ?? "",
    [descriptions, selectedLanguage],
  )

  const isLong = currentText.length > COLLAPSED_TEXT_LENGTH
  const displayedText = useMemo(
    () => (isLong && !expanded ? `${currentText.slice(0, COLLAPSED_TEXT_LENGTH)}...` : currentText),
    [currentText, isLong, expanded],
  )

  const languageItems = descriptions?.map(d => ({ value: d.language, label: formatLanguageByCode(d.language)! })) ?? []

  return (
    <div className="divide-y divide-gray-300 rounded-lg border border-gray-300 bg-gray-100">
      <div className="flex flex-col gap-6 p-4 sm:p-6">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <span className="text-xl leading-6 font-semibold">{descriptionLabel}</span>
          {hasMultipleLanguages && (
            <DropdownTertiary
              isMulti={false}
              className="w-fit"
              controlled={true}
              size="medium"
              items={languageItems}
              value={selectedLanguage}
              onChange={item => setSelectedLanguage(item.value!)}
            />
          )}
        </div>
        <div>
          <span className="text-2sm leading-5 whitespace-pre-wrap">{displayedText}</span>
        </div>
      </div>
      {isLong && (
        <div className="flex justify-center py-4">
          <ShowMoreButton
            className="px-4 text-2xs"
            isExpanded={expanded}
            onExpand={setExpanded}
            showMoreLabel={showMoreLabel}
            showLessLabel={showLessLabel}
          />
        </div>
      )}
    </div>
  )
}
