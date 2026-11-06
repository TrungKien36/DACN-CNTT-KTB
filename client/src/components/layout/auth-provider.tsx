"use client";

import React, { useEffect } from "react";
import { useAuthStore } from "@/lib/store/auth-store";

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const hydrateMe = useAuthStore((state) => state.hydrateMe);

  useEffect(() => {
    // Restore live session once on app mount before protected routes decide 403 or redirect
    if (process.env.NEXT_PUBLIC_DEMO_ONLY === "true") {
      void useAuthStore.getState().loginDemo("student");
    } else {
      void hydrateMe();
    }
  }, [hydrateMe]);

  return <>{children}</>;
}
