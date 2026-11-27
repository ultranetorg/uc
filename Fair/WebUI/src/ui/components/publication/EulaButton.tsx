import { memo, MouseEvent } from "react"

export type EulaButtonProps = {
  label: string
  onClick: (e: MouseEvent<HTMLButtonElement>) => void
}

export const EulaButton = memo(({ label, onClick }: EulaButtonProps) => (
  <button
    type="button"
    className="flex cursor-pointer items-center justify-between rounded-lg border border-[#D7DDEB] bg-[#F3F5F8] p-4 text-left text-2sm leading-4.5 font-medium sm:px-6"
    onClick={onClick}
  >
    {label}
  </button>
))
