import { FloatingPortal } from "@floating-ui/react"
import { memo, useCallback } from "react"
import { twMerge } from "tailwind-merge"

import { SvgChevronDownAltSm } from "assets"
import { useCloseOnResize, useSubmenu } from "hooks"
import { Distributive, PropsWithClassName } from "types"

import { DistributiveMenu } from "./DistributiveMenu"
import { BUTTON_CLASSNAME } from "./styles"
import { getLabel, LINK_PROPS } from "./utils"

type DistributiveButtonBaseProps = {
  distributive: Distributive
}

export type DistributiveButtonProps = PropsWithClassName & DistributiveButtonBaseProps

const DistributiveDropdownButton = memo(({ className, distributive }: DistributiveButtonProps) => {
  const { source } = distributive
  const label = getLabel(distributive)

  const menu = useSubmenu({ placement: "bottom-end", offset: 4, trigger: "click" })
  const { setOpen } = menu

  const handleSelect = useCallback(() => setOpen(false), [setOpen])

  useCloseOnResize(handleSelect, menu.isOpen)

  return (
    <>
      {/* The menu is placed against the whole group, but only the button part toggles it */}
      <div className={twMerge("flex gap-0.5", className)} ref={menu.refs.setPositionReference}>
        {source ? (
          <>
            <a className={twMerge(BUTTON_CLASSNAME, "flex-1 rounded-e-none")} href={source} {...LINK_PROPS}>
              {label}
            </a>
            <button
              className={twMerge(BUTTON_CLASSNAME, "rounded-s-none px-3")}
              type="button"
              ref={menu.refs.setReference}
              {...menu.getReferenceProps()}
            >
              <SvgChevronDownAltSm className="stroke-white" />
            </button>
          </>
        ) : (
          <button
            className={twMerge(BUTTON_CLASSNAME, "relative flex-1 text-center")}
            type="button"
            ref={menu.refs.setReference}
            {...menu.getReferenceProps()}
          >
            {label}
            <SvgChevronDownAltSm className="absolute right-4 stroke-white" />
          </button>
        )}
      </div>
      {menu.isOpen && (
        <FloatingPortal>
          <DistributiveMenu
            ref={menu.refs.setFloating}
            style={menu.floatingStyles}
            distributives={distributive.distributives ?? []}
            parentNodeId={menu.nodeId}
            onSelect={handleSelect}
            {...menu.getFloatingProps()}
          />
        </FloatingPortal>
      )}
    </>
  )
})

export const DistributiveButton = memo(({ className, distributive }: DistributiveButtonProps) => {
  if (distributive.distributives?.length) {
    return <DistributiveDropdownButton className={className} distributive={distributive} />
  }

  if (!distributive.source) {
    return null
  }

  return (
    <a className={twMerge(BUTTON_CLASSNAME, className)} href={distributive.source} {...LINK_PROPS}>
      {getLabel(distributive)}
    </a>
  )
})
