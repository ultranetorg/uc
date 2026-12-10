import { Distributive } from "types"

export const LINK_PROPS = { target: "_blank", rel: "noopener noreferrer" } as const

export const getLabel = ({ name, type }: Distributive): string => name || type
