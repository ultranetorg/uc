import { memo, useMemo, useState } from "react"
import { TFunction } from "i18next"
import { sortBy } from "lodash"
import { twMerge } from "tailwind-merge"

import { Distributive, MusicAlbum } from "types"
import { TabsList, TabsProvider } from "ui/components/Tabs"

import { DistributivesList } from "../ReleasesInfo"

import { AlbumInfo } from "./AlbumInfo"

export type MusicAlbumsProps = {
  t: TFunction
  albums: MusicAlbum[]
  distributives: Distributive[]
}

export const MusicAlbums = memo(({ t, albums, distributives }: MusicAlbumsProps) => {
  const [selectedAlbum, setSelectedAlbum] = useState<MusicAlbum>()

  const sortedAlbums = useMemo(() => sortBy(albums, x => x.number ?? 0), [albums])
  const album = selectedAlbum && sortedAlbums.includes(selectedAlbum) ? selectedAlbum : sortedAlbums[0]

  if (!album && distributives.length === 0) return null

  const albumTabs = sortedAlbums.map((x, i) => ({ key: String(i), label: x.title }))

  return (
    <div className="@container flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:p-6">
      {album && (
        <span className="text-xl leading-6 font-semibold">
          {sortedAlbums.length > 1 ? t("albums") : t("tracklist")}
        </span>
      )}

      {albumTabs.length > 1 && (
        <TabsProvider
          defaultKey={albumTabs[0].key}
          activeKey={String(sortedAlbums.indexOf(album))}
          onActiveKeyChange={x => setSelectedAlbum(sortedAlbums[Number(x)])}
        >
          <TabsList
            className="flex flex-wrap gap-2 xs:flex-nowrap xs:gap-6"
            itemClassName="h-6 cursor-pointer text-2sm leading-4.5 text-gray-500 hover:text-gray-900"
            activeItemClassName="border-box border-b-2 border-gray-900 pb-2 text-gray-900"
            items={albumTabs}
          />
        </TabsProvider>
      )}

      {album && <AlbumInfo t={t} album={album} showAlbumInfo={albums && albums.length > 1} />}

      {/* The distributives are of the whole product, not of the selected album */}
      {distributives.length > 0 && (
        <div className={twMerge(album && "pt-4")}>
          <DistributivesList distributives={distributives} />
        </div>
      )}
    </div>
  )
})
