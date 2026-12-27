import { AcademicPreset } from './theme';

type Tokens = Record<string, any>;

/** Follows references such as `{primary.700}` or `{green.800}` down to a hex colour. */
function resolve(value: string): string {
  const reference = /^\{(\w+)\.(\w+)\}$/.exec(value);
  if (!reference) return value;
  const preset = AcademicPreset as Tokens;
  const [, palette, shade] = reference;
  const source =
    palette === 'primary' ? preset['semantic']['primary'] : preset['primitive'][palette];
  return resolve(source[shade]);
}

function luminance(hex: string): number {
  const full = hex.length === 4 ? hex.replace(/[0-9a-f]/gi, '$&$&') : hex;
  const [r, g, b] = [1, 3, 5].map((start) => {
    const channel = parseInt(full.slice(start, start + 2), 16) / 255;
    return channel <= 0.04045 ? channel / 12.92 : ((channel + 0.055) / 1.055) ** 2.4;
  });
  return 0.2126 * r + 0.7152 * g + 0.0722 * b;
}

function contrast(first: string, second: string): number {
  const [dark, light] = [luminance(resolve(first)), luminance(resolve(second))].sort(
    (a, b) => a - b,
  );
  return (light + 0.05) / (dark + 0.05);
}

describe('theme', () => {
  const preset = AcademicPreset as Tokens;
  const primary = preset['semantic']['colorScheme']['light']['primary'];

  it('uses green as the primary colour', () => {
    expect(resolve('{primary.500}')).toBe(resolve('{green.500}'));
  });

  it.each(['color', 'hoverColor', 'activeColor'])(
    'keeps 4.5:1 for primary %s, as text and as background',
    (state) => {
      expect(contrast(primary[state], primary['contrastColor'])).toBeGreaterThanOrEqual(4.5);
      expect(contrast(primary[state], '#ffffff')).toBeGreaterThanOrEqual(4.5);
    },
  );

  it.each(['success', 'error'])('keeps 4.5:1 for %s notice titles', (severity) => {
    const color = preset['components']['toast']['colorScheme']['light'][severity]['color'];
    const tint = severity === 'error' ? '{red.50}' : '{green.50}';

    expect(contrast(color, tint)).toBeGreaterThanOrEqual(4.5);
  });
});
