import { IApiService } from "./api-service";
import { liveApiService } from "./live-api";
import { mockApiService } from "./mock-api";
import { useAuthStore } from "@/lib/store/auth-store";

export function getApiService(demoModeOverride?: boolean): IApiService {
  if (process.env.NEXT_PUBLIC_DEMO_ONLY === "true") return mockApiService;
  const isDemo =
    demoModeOverride !== undefined
      ? demoModeOverride
      : useAuthStore.getState().demoMode;

  if (isDemo) {
    return mockApiService;
  }
  return liveApiService;
}

export { liveApiService, mockApiService };
export * from "./api-service";
export * from "./api-client";
