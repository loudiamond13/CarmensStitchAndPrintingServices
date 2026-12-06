// File sizes as text. Kept apart from images.ts so the quote form's first piece shows the photo rules line without
// loading the photo code (D-43); images.ts re-exports both.

const BYTES_PER_KB = 1024;
const BYTES_PER_MB = 1_048_576;

/** The size limit in whole MB, or KB or bytes for a small configured limit, as the server writes it. */
export function sizeText(bytes: number): string {
  if (bytes >= BYTES_PER_MB) return `${String(Math.floor(bytes / BYTES_PER_MB))} MB`;
  if (bytes >= BYTES_PER_KB) return `${String(Math.floor(bytes / BYTES_PER_KB))} KB`;
  return `${String(bytes)} bytes`;
}

/** The size of one picked file: MB with one decimal ("2.4 MB"), or whole KB, or bytes. */
export function fileSizeText(bytes: number): string {
  if (bytes >= BYTES_PER_MB) return `${String(Number((bytes / BYTES_PER_MB).toFixed(1)))} MB`;
  return sizeText(bytes);
}
