import { createContext, useContext, useMemo } from "react";
import { useStore } from "./StoreContext";

const ReferenceDataContext = createContext(null);

/**
 * Exposes derived active/all categories & locations plus CRUD actions from the store.
 */
export function ReferenceDataProvider({ children }) {
  const {
    categories,
    locations,
    addCategory,
    updateCategory,
    deleteCategory,
    addLocation,
    updateLocation,
    deleteLocation,
  } = useStore();

  const activeCategoryNames = useMemo(
    () => (categories || []).filter((c) => c.isActive).map((c) => c.name),
    [categories]
  );

  const activeLocationNames = useMemo(
    () => (locations || []).filter((l) => l.isActive).map((l) => l.name),
    [locations]
  );

  const allCategoryNames = useMemo(
    () => (categories || []).map((c) => c.name),
    [categories]
  );

  const allLocationNames = useMemo(
    () => (locations || []).map((l) => l.name),
    [locations]
  );

  const value = useMemo(
    () => ({
      categories,
      locations,
      activeCategoryNames,
      activeLocationNames,
      allCategoryNames,
      allLocationNames,
      addCategory,
      updateCategory,
      deleteCategory,
      addLocation,
      updateLocation,
      deleteLocation,
    }),
    [
      categories,
      locations,
      activeCategoryNames,
      activeLocationNames,
      allCategoryNames,
      allLocationNames,
      addCategory,
      updateCategory,
      deleteCategory,
      addLocation,
      updateLocation,
      deleteLocation,
    ]
  );

  return <ReferenceDataContext.Provider value={value}>{children}</ReferenceDataContext.Provider>;
}

export function useReferenceData() {
  const ctx = useContext(ReferenceDataContext);
  if (!ctx) throw new Error("useReferenceData must be used within ReferenceDataProvider");
  return ctx;
}
