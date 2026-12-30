import { createContext, useCallback, useContext, useMemo, useState } from "react";
import { roleIdFromLabel } from "@/utils/rbac";
import { useStore } from "./StoreContext";

const AuthContext = createContext(null);

/**
 * Manages the active authenticated session separately from domain inventory data.
 * Authoritative role and status are always derived live from the user directory.
 */
export function AuthProvider({ children }) {
  const { users, registerAccount } = useStore();
  const [authMode, setAuthMode] = useState("signin");
  const [sessionUserId, setSessionUserId] = useState(null);

  const activeUser = useMemo(
    () => (sessionUserId ? users.find((u) => u.id === sessionUserId) || null : null),
    [sessionUserId, users]
  );

  const activeRole = activeUser ? roleIdFromLabel(activeUser.role) : null;

  const signIn = useCallback((user) => {
    setSessionUserId(user.id);
    return roleIdFromLabel(user.role);
  }, []);

  const signUp = useCallback(
    (payload) => {
      const { user, duplicate } = registerAccount({ ...payload, role: "Campus User" });
      if (duplicate) {
        return { error: "An account with this email already exists. Please sign in instead." };
      }
      if (user) {
        setSessionUserId(user.id);
      }
      return { user };
    },
    [registerAccount]
  );

  const signOut = useCallback(() => {
    setSessionUserId(null);
    setAuthMode("signin");
  }, []);

  const value = useMemo(
    () => ({
      authMode,
      setAuthMode,
      sessionUserId,
      activeUser,
      activeRole,
      signIn,
      signUp,
      signOut,
    }),
    [authMode, sessionUserId, activeUser, activeRole, signIn, signUp, signOut]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
