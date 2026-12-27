import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';

const SHADES = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 950];

// Aura's default shades (500 for buttons, 600/700 for notices) fall below 4.5:1,
// so the colours used for text are darkened here.
export const AcademicPreset = definePreset(Aura, {
  semantic: {
    primary: Object.fromEntries(SHADES.map((shade) => [shade, `{green.${shade}}`])),
    colorScheme: {
      light: {
        primary: {
          color: '{primary.700}',
          contrastColor: '#ffffff',
          hoverColor: '{primary.800}',
          activeColor: '{primary.900}',
        },
      },
    },
  },
  components: {
    toast: {
      colorScheme: {
        light: {
          success: { color: '{green.800}' },
          warn: { color: '{yellow.800}' },
          error: { color: '{red.800}' },
        },
      },
    },
  },
});
