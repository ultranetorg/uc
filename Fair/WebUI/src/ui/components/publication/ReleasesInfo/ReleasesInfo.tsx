import { memo, useMemo } from "react"
import { TFunction } from "i18next"
import { useTranslation } from "react-i18next"

import { Release } from "types"
import { TabContent, TabsList, TabsListItem, TabsProvider } from "ui/components/Tabs"
import { formatDate } from "utils"

import { DistributivesList } from "./DistributivesList"
import { HardwareRequirements } from "./HardwareRequirements"
import { SoftwareRequirements } from "./SoftwareRequirements"
import { buildTabKey as buildTabKeys } from "./utils"

interface ReleaseContentProps {
  t: TFunction
  release: Release
}

const ReleaseContent = memo(({ t, release }: ReleaseContentProps) => {
  const { software, hardware } = release.requirements ?? {}

  return (
    <>
      <DistributivesList distributives={release.distributives} />

      <div className="flex flex-col">
        <div>
          <span>{t("labels:version")}</span> {release.version}
        </div>
        {release.date && (
          <div>
            <span>{t("labels:releaseDate")}</span> {formatDate(release.date)}
          </div>
        )}
      </div>

      {!!software?.length && <SoftwareRequirements t={t} requirements={software} />}

      {(hardware?.minimal || hardware?.recommended) && (
        <HardwareRequirements t={t} minimal={hardware.minimal} recommended={hardware.recommended} />
      )}
    </>
  )
})

type ReleaseTabsListItem = { release: Release } & TabsListItem

export interface ReleasesInfoProps {
  label: string
  releases: Release[]
}

export const ReleasesInfo = memo(({ label, releases }: ReleasesInfoProps) => {
  const { t } = useTranslation()

  const tabs = useMemo(() => {
    const keys = buildTabKeys(releases)
    return releases.map<ReleaseTabsListItem>((x, i) => ({ key: keys[i], label: x.name, release: x }))
  }, [releases])

  return (
    <div className="flex flex-col gap-4 rounded-lg border border-gray-300 bg-gray-100 p-4 sm:gap-8 sm:p-6">
      <span className="text-xl leading-6 font-semibold">{label}</span>
      {releases.length === 1 ? (
        <ReleaseContent t={t} release={releases[0]} />
      ) : (
        <TabsProvider defaultKey={tabs[0].key}>
          <TabsList
            className="flex flex-wrap gap-2 xs:flex-nowrap xs:gap-6"
            itemClassName="h-6 cursor-pointer text-2sm leading-4.5 text-gray-500 hover:text-gray-900"
            activeItemClassName="border-box border-b-2 border-gray-900 pb-2 text-gray-900"
            items={tabs}
          />
          {tabs.map(({ key, release }) => (
            <TabContent when={key} key={key}>
              <ReleaseContent t={t} release={release} />
            </TabContent>
          ))}
        </TabsProvider>
      )}
    </div>
  )
})
