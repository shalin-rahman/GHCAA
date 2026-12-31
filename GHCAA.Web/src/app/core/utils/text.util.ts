// Whitespace and control or format characters do not count. A little stricter than the API, which
// still counts zero-width characters.
export function visibleLength(text: string): number {
  return text.trim().replace(/[\s\p{C}]/gu, '').length;
}
