import type { Profile, Role } from "./api";

// Tillfällig globalt tillstånd för applikationens skrov.
export const state = {
  me: null as Profile | null,
  notice: "",
  busy: false,
};

export function navigate(hash: string) {
  location.hash = hash;
}

export function fmtDate(iso: string): string {
  return new Date(iso).toLocaleString("sv-SE", {
    year: "numeric",
    month: "short",
    day: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export const ROLE_LABELS: Record<Role, string> = {
  student: "Student",
  student_rep: "Studentrepresentant",
  teacher: "Lärare",
  admin: "Administratör",
};

// Reaktionstyper måste stämma med CHECK-villkoret i 0002_posts.sql.
export const REACTIONS: { value: string; emoji: string; label: string }[] = [
  { value: "thumbs_up", emoji: "👍", label: "Tumme upp" },
  { value: "heart", emoji: "❤️", label: "Hjärta" },
  { value: "party", emoji: "🥳", label: "Fest" },
  { value: "thinking", emoji: "🤔", label: "Tänkande" },
  { value: "laugh", emoji: "😂", label: "Skratt" },
  { value: "surprised", emoji: "😮", label: "Förvånad" },
  { value: "sad", emoji: "😢", label: "Sorg" },
  { value: "pray", emoji: "🙏", label: "Tack" },
];

export function isStaff(role: Role | undefined): boolean {
  return role === "teacher" || role === "admin";
}

export function message(err: unknown): string {
  return err instanceof Error ? err.message : "Okänt fel inträffade.";
}

// act() kör en API-åtgärd, fångar fel i notisen och uppdaterar vyn.
// app.ts registrerar refresh-funktionen med setRefresh() vid start.
let refresh: () => void = () => {};

export function setRefresh(fn: () => void) {
  refresh = fn;
}

export async function act(fn: () => Promise<unknown>) {
  if (state.busy) return;
  state.busy = true;
  try {
    await fn();
  } catch (err) {
    state.notice = message(err);
  } finally {
    state.busy = false;
    refresh();
  }
}