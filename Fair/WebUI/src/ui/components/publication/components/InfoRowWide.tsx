import { memo } from "react"

import { InfoRow, InfoRowProps } from "./InfoRow"

type InfoRowWideProps = Omit<InfoRowProps, "labelClassName">

export const InfoRowWide = memo((props: InfoRowWideProps) => <InfoRow labelClassName={"sm:w-30"} {...props} />)
