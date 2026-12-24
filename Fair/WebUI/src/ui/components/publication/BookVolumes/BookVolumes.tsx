import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy } from "lodash"
import { twMerge } from "tailwind-merge"

import { BookVolume, Distributive } from "types"
import { TabsList, TabsProvider } from "ui/components/Tabs"

import { TrackList } from "../MusicVolumes/TrackList"
import { DistributivesList } from "../ReleasesInfo"

import { BookVolumeInfo } from "./BookVolumeInfo"
import { getLocalizedTitle } from "./utils"

export type BookVolumesProps = {
  t: TFunction
  volumes: BookVolume[]
  originalLanguage?: string
  distributives?: Distributive[]
}

export const BookVolumes = memo(({ t, volumes, originalLanguage, distributives }: BookVolumesProps) => {
  const [selectedVolume, setSelectedVolume] = useState<BookVolume>()

  const sortedVolumes = useMemo(() => sortBy(volumes, x => x.number ?? 0), [volumes])
  const volume = selectedVolume && sortedVolumes.includes(selectedVolume) ? selectedVolume : sortedVolumes[0]

  const hasSeveralVolumes = sortedVolumes.length > 1
  const chapters = volume?.chapters ?? []

  // The only book is described in BookInfo, so without chapters there is nothing to show but the distributives
  if (!hasSeveralVolumes && chapters.length === 0 && !distributives) return null

  const volumeTabs = sortedVolumes.map((x, i) => ({ key: String(i), label: getLocalizedTitle(x, originalLanguage) }))

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      <span className="text-xl leading-6 font-semibold">
        {hasSeveralVolumes ? t("books") : chapters.length > 0 ? t("chapters") : t("downloads")}
      </span>

      {hasSeveralVolumes && (
        <>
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
          <BookVolumeInfo t={t} volume={volume} originalLanguage={originalLanguage} />
        </>
      )}

      {volume?.total !== undefined && chapters.length > 0 && chapters.length < volume.total && (
        <span className="text-2xs leading-4 text-gray-500">
          {t("chaptersOf", { count: chapters.length, total: volume.total })}
        </span>
      )}

      <TrackList tracks={chapters} />

      {/* The distributives are of the whole product, not of the selected book */}
      {distributives && (
        <div className={twMerge((hasSeveralVolumes || chapters.length > 0) && "pt-4")}>
          <DistributivesList distributives={distributives} />
        </div>
      )}
    </div>
  )
})
