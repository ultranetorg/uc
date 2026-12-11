import { memo, ReactNode } from "react"

import { LABEL_CLASSNAME, VALUE_CLASSNAME } from "./styles"

type RowProps = {
  label: string
  children: ReactNode
}

export const Row = memo(({ label, children }: RowProps) => (
  <div className="flex flex-col gap-2">
    <span className={LABEL_CLASSNAME}>{label}</span>
    <div className={VALUE_CLASSNAME}>{children}</div>
  </div>
))
