import { useEffect } from "react"

export const useCloseOnResize = (onClose: () => void, enabled = true) => {
  useEffect(() => {
    if (!enabled) {
      return
    }

    window.addEventListener("resize", onClose)

    return () => window.removeEventListener("resize", onClose)
  }, [onClose, enabled])
}
