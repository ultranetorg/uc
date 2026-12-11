import { FloatingPortal } from "@floating-ui/react"
import { forwardRef, HTMLAttributes, memo } from "react"
import { twMerge } from "tailwind-merge"

import { SvgChevronRightSm } from "assets"
import { useSubmenu } from "hooks"
import { Distributive } from "types"
import { makeKey } from "utils"

import { MENU_CLASSNAME, MENU_ITEM_CLASSNAME } from "./styles"
import { getLabel, LINK_PROPS } from "./utils"

export type DistributiveMenuItemProps = {
  distributive: Distributive
  parentNodeId?: string
  onSelect: () => void
}

const DistributiveMenuItem = memo(({ distributive, parentNodeId, onSelect }: DistributiveMenuItemProps) => {
  const { source } = distributive
  const children = distributive.distributives ?? []
  const hasChildren = children.length > 0
  const label = getLabel(distributive)

  const submenu = useSubmenu({ placement: "right-start", offset: 2, customParentId: parentNodeId })

  if (!hasChildren && !source) {
    return null
  }

  // Without a source the item only opens the nested menu, so the menu stays open
  const handleClick = source ? onSelect : () => submenu.setOpen(true)

  return (
    <>
      <a
        className={MENU_ITEM_CLASSNAME}
        title={label}
        ref={submenu.refs.setReference}
        {...(source ? { href: source, ...LINK_PROPS } : undefined)}
        {...(hasChildren ? submenu.getReferenceProps({ onClick: handleClick }) : { onClick: handleClick })}
      >
        <span className="truncate first-letter:uppercase">{label}</span>
        {hasChildren && <SvgChevronRightSm className="size-4 shrink-0 stroke-gray-400" />}
      </a>
      {hasChildren && submenu.isOpen && (
        <FloatingPortal>
          <DistributiveMenu
            ref={submenu.refs.setFloating}
            style={submenu.floatingStyles}
            distributives={children}
            parentNodeId={submenu.nodeId}
            onSelect={onSelect}
            {...submenu.getFloatingProps()}
          />
        </FloatingPortal>
      )}
    </>
  )
})

export type DistributiveMenuProps = HTMLAttributes<HTMLDivElement> & {
  distributives: Distributive[]
  parentNodeId?: string
  onSelect: () => void
}

export const DistributiveMenu = forwardRef<HTMLDivElement, DistributiveMenuProps>(
  ({ className, distributives, parentNodeId, onSelect, ...rest }, ref) => (
    <div ref={ref} className={twMerge(MENU_CLASSNAME, className)} {...rest}>
      {distributives.map((x, i) => (
        <DistributiveMenuItem
          key={makeKey(i, getLabel(x))}
          distributive={x}
          parentNodeId={parentNodeId}
          onSelect={onSelect}
        />
      ))}
    </div>
  ),
)
