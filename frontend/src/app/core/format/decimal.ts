/** Digits with up to two decimals: no sign, no exponent, no thousands. */
export const DECIMAL = /^(\d+(\.\d{0,2})?|\.\d{1,2})$/;

/** A decimal is accepted with a comma, and always written with a point. */
export const withPoint = (text: string) => text.replaceAll(',', '.');

/**
 * A bound of a range as typed: empty for none, `null` for what is not one, otherwise the number
 * written the one way it travels.
 */
export function readBound(text: string, highest: number): string | null {
  const typed = withPoint(text.trim());
  if (!typed) return '';
  return DECIMAL.test(typed) && Number(typed) <= highest ? String(Number(typed)) : null;
}

export const isReversed = (from: string, to: string) =>
  !!from && !!to && Number(from) > Number(to);
