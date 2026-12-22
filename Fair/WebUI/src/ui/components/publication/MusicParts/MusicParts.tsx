import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy } from "lodash"
import { twMerge } from "tailwind-merge"

import { Distributive, MusicPart } from "types"
import { TabsList, TabsProvider } from "ui/components/Tabs"

import { DistributivesList } from "../ReleasesInfo"

import { PartInfo } from "./PartInfo"

export type MusicPartsProps = {
  t: TFunction
  parts: MusicPart[]
  distributives: Distributive[]
}

export const MusicParts = memo(({ t, parts, distributives }: MusicPartsProps) => {
  const [selectedPart, setSelectedPart] = useState<MusicPart>()

  // A part without tracks, a cover and credits has nothing to show
  const sortedParts = useMemo(
    () =>
      sortBy(
        parts.filter(x => x.tracks.length > 0 || x.cover || x.credits?.length),
        x => x.number ?? 0,
      ),
    [parts],
  )
  const part = selectedPart && sortedParts.includes(selectedPart) ? selectedPart : sortedParts[0]

  if (!part && distributives.length === 0) return null

  const partTabs = sortedParts.map((x, i) => ({ key: String(i), label: x.title }))

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      {part && (
        <span className="text-xl leading-6 font-semibold">{sortedParts.length > 1 ? t("albums") : t("tracklist")}</span>
      )}

      {partTabs.length > 1 && (
        <TabsProvider
          defaultKey={partTabs[0].key}
          activeKey={String(sortedParts.indexOf(part))}
          onActiveKeyChange={x => setSelectedPart(sortedParts[Number(x)])}
        >
          <TabsList
            className="flex flex-wrap gap-2 xs:flex-nowrap xs:gap-6"
            itemClassName="h-6 cursor-pointer text-2sm leading-4.5 text-gray-500 hover:text-gray-900"
            activeItemClassName="border-box border-b-2 border-gray-900 pb-2 text-gray-900"
            items={partTabs}
          />
        </TabsProvider>
      )}

      {part && <PartInfo t={t} part={part} showPartInfo={sortedParts.length > 1} />}

      {/* The distributives are of the whole product, not of the selected part */}
      {distributives.length > 0 && (
        <div className={twMerge(part && "pt-4")}>
          <DistributivesList distributives={distributives} />
        </div>
      )}
    </div>
  )
})
