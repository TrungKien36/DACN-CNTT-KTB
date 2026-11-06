// One generation covers storage writes and HTTP retries as well as UI state.
let generation = 0;
let restoreAllowed = true;
const listeners = new Set<() => void>();
export const sessionGeneration = () => generation;
export const canRestoreSession = () => restoreAllowed;
export const isCurrentSession = (version: number) => version === generation;
export function clearAccessToken() {
  if (typeof window !== "undefined") sessionStorage.removeItem("accessToken");
}
export function beginSession(allowRestore: boolean) {
  generation++;
  restoreAllowed = allowRestore;
  clearAccessToken();
  listeners.forEach(listener => listener());
  return generation;
}
export function commitAccessToken(token: string, version: number) {
  if (!isCurrentSession(version) || !restoreAllowed) return false;
  if (typeof window !== "undefined") sessionStorage.setItem("accessToken", token);
  return true;
}
export function onSessionChange(listener: () => void) {
  listeners.add(listener);
  return () => { listeners.delete(listener); };
}
