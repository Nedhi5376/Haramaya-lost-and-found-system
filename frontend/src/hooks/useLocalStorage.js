import { useCallback, useEffect, useState } from "react";

/**
 * Persists React state in localStorage with safe JSON parsing/serialization.
 *
 * @template T
 * @param {string} key - localStorage key.
 * @param {T | (() => T)} initialValue - Default value when no valid entry exists.
 * @param {(parsed: unknown) => T} [deserialize] - Optional normalizer applied to loaded JSON.
 * @returns {[T, Function, Function]} `[value, setValue, removeValue]`.
 */
export function useLocalStorage(key, initialValue, deserialize) {
  const [value, setValue] = useState(() => {
    const fallback = typeof initialValue === "function" ? initialValue() : initialValue;
    try {
      const raw = localStorage.getItem(key);
      if (raw === null) return fallback;
      const parsed = JSON.parse(raw);
      return deserialize ? deserialize(parsed) : parsed;
    } catch {
      return fallback;
    }
  });

  useEffect(() => {
    try {
      localStorage.setItem(key, JSON.stringify(value));
    } catch {
      // ignore storage quota errors
    }
  }, [key, value]);

  const removeValue = useCallback(() => {
    try {
      localStorage.removeItem(key);
    } catch {
      // ignore storage errors
    }
    setValue(typeof initialValue === "function" ? initialValue() : initialValue);
  }, [key, initialValue]);

  return [value, setValue, removeValue];
}
