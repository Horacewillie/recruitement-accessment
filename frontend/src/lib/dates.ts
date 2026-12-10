/**
 * Date helpers. The API stores and returns UTC instants; users pick dates in their
 * own time zone through <input type="datetime-local">, whose value has no zone.
 * Parsing the parts explicitly (instead of `new Date("YYYY-MM-DD")`, which is read as
 * UTC midnight) avoids the classic off-by-one-day bug.
 */

const pad = (n: number) => String(n).padStart(2, '0');

/** UTC ISO string -> "YYYY-MM-DDTHH:mm" in the browser's local time zone. */
export function toLocalInputValue(isoUtc: string): string {
  const d = new Date(isoUtc);
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** Parses "YYYY-MM-DDTHH:mm" as local wall-clock time. Returns null if malformed. */
export function parseLocalInput(value: string): Date | null {
  const match = /^(\d{4})-(\d{2})-(\d{2})T(\d{2}):(\d{2})$/.exec(value);
  if (!match) return null;
  const [, y, mo, d, h, mi] = match.map(Number) as [number, number, number, number, number, number];
  const date = new Date(y, mo - 1, d, h, mi, 0, 0);
  // Reject overflow such as 2026-02-31.
  if (date.getFullYear() !== y || date.getMonth() !== mo - 1 || date.getDate() !== d) return null;
  return date;
}

/** "YYYY-MM-DDTHH:mm" local -> UTC ISO string for the API. */
export function localInputToUtcIso(value: string): string {
  const date = parseLocalInput(value);
  if (!date) throw new Error(`Invalid local date-time: ${value}`);
  return date.toISOString();
}

/** Default due date for new tasks: tomorrow at 17:00 local time. */
export function defaultDueInputValue(now: Date = new Date()): string {
  const d = new Date(now.getFullYear(), now.getMonth(), now.getDate() + 1, 17, 0);
  return toLocalInputValue(d.toISOString());
}

export function formatDateTime(isoUtc: string): string {
  return new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(isoUtc));
}
