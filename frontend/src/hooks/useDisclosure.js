import { useCallback, useState } from "react";

/**
 * Manages boolean open/close UI state for modals, drawers, and popovers.
 *
 * @param {boolean} [initial=false] - Initial open state.
 * @returns {{ isOpen: boolean, open: Function, close: Function, toggle: Function, setIsOpen: Function }}
 */
export function useDisclosure(initial = false) {
  const [isOpen, setIsOpen] = useState(initial);
  const open = useCallback(() => setIsOpen(true), []);
  const close = useCallback(() => setIsOpen(false), []);
  const toggle = useCallback(() => setIsOpen((prev) => !prev), []);
  return { isOpen, open, close, toggle, setIsOpen };
}
