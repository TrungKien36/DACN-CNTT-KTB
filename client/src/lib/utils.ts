import { type ClassValue, clsx } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]) {
  return twMerge(clsx(inputs));
}

export function formatTime(seconds: number): string {
  const mins = Math.floor(seconds / 60);
  const secs = seconds % 60;
  return `${mins.toString().padStart(2, "0")}:${secs.toString().padStart(2, "0")}`;
}

export function getCefrColor(cefr: string): string {
  switch (cefr?.toUpperCase()) {
    case "A1":
      return "bg-slate-100 text-slate-700 border-slate-300";
    case "A2":
      return "bg-blue-50 text-blue-700 border-blue-200";
    case "B1":
      return "bg-emerald-50 text-emerald-700 border-emerald-200";
    case "B2":
      return "bg-teal-50 text-teal-700 border-teal-200";
    case "C1":
      return "bg-indigo-50 text-indigo-700 border-indigo-200";
    case "C2":
      return "bg-purple-50 text-purple-700 border-purple-200";
    default:
      return "bg-slate-100 text-slate-700 border-slate-200";
  }
}
