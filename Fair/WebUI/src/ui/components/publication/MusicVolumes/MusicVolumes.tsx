import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy } from "lodash"
import { twMerge } from "tailwind-merge"

import { Distributive, MusicVolume } from "types"
import { TabsList, TabsProvider } from "ui/components/Tabs"

import { DistributivesList } from "../ReleasesInfo"

import { VolumeInfo } from "./VolumeInfo"

export type MusicVolumesProps = {
  t: TFunction
  volumes: MusicVolume[]
  distributives?: Distributive[]
}

export const MusicVolumes = memo(({ t, volumes, distributives }: MusicVolumesProps) => {
  const [selectedVolume, setSelectedVolume] = useState<MusicVolume>()

  // A volume without tracks and a cover has nothing to show
  const sortedVolumes = useMemo(
    () =>
      sortBy(
        volumes.filter(x => x.tracks.length > 0 || x.cover),
        x => x.number ?? 0,
      ),
    [volumes],
  )
  const volume = selectedVolume && sortedVolumes.includes(selectedVolume) ? selectedVolume : sortedVolumes[0]

  const volumeTabs = sortedVolumes.map((x, i) => ({ key: String(i), label: x.title }))

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      {(volume || distributives) && (
        <span className="text-xl leading-6 font-semibold">
          {!volume ? t("downloads") : sortedVolumes.length > 1 ? t("albums") : t("tracklist")}
        </span>
      )}

      {volumeTabs.length > 1 && (
        <TabsProvider
          defaultKey={volumeTabs[0].key}
          activeKey={String(sortedVolumes.indexOf(volume))}
          onActiveKeyChange={x => setSelectedVolume(sortedVolumes[Number(x)])}
        >
          <TabsList
            className="flex flex-wrap gap-x-6 gap-y-3"
            itemClassName="h-6 cursor-pointer text-2sm leading-4.5 text-gray-500 hover:text-gray-900"
            activeItemClassName="border-box border-b-2 border-gray-900 pb-2 text-gray-900"
            items={volumeTabs}
          />
        </TabsProvider>
      )}

      {volume && <VolumeInfo t={t} volume={volume} showVolumeInfo={sortedVolumes.length > 1} />}

      {/* The distributives are of the whole product, not of the selected volume */}
      {distributives && (
        <div className={twMerge(volume && "pt-4")}>
          <DistributivesList distributives={distributives} />
        </div>
      )}
    </div>
  )
})
