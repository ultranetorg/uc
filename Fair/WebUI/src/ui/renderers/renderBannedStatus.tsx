import { TFunction } from "i18next"

import { Badge } from "ui/components"
import { formatDateInSecs } from "utils"

export const renderBannedStatus = (t: TFunction, bannedTill: number) =>
  bannedTill !== 0 ? (
    <Badge variant="warning">{t("common:bannedUntil", { date: formatDateInSecs(bannedTill) })}</Badge>
  ) : (
    <span className="text-gray-500">{t("common:active")}</span>
  )
