export function parseUtc(value: string): number {
  const hasTimeZone = /(Z|[+-]\d{2}:\d{2})$/i.test(value);
  return Date.parse(hasTimeZone ? value : `${value}Z`);
}

export function formatDuration(totalSeconds: number): string {
  const seconds = Math.max(0, Math.floor(totalSeconds));
  const minutes = Math.floor(seconds / 60);
  return `${String(minutes).padStart(2, '0')}:${String(seconds % 60).padStart(2, '0')}`;
}