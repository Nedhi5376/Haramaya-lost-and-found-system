import { useEffect, useState } from "react";

/**
 * Delays updating a value until after `delay` ms without changes.
 *
 * @template T
 * @param {T} value - Input value.
 * @param {number} [delay=250] - Delay in milliseconds.
 * @returns {T} Debounced value.
 */
export function useDebounce(value, delay = 250) {
  const [debounced, setDebounced] = useState(value);

  useEffect(() => {
    const timer = setTimeout(() => setDebounced(value), delay);
    return () => clearTimeout(timer);
  }, [value, delay]);

  return debounced;
}
