import { defineConfig } from 'vitest/config';

export default defineConfig({
  test: {
    // The page tests drive whole screens; on a loaded or instrumented run they pass the default 5 s.
    testTimeout: 20_000,
  },
});
