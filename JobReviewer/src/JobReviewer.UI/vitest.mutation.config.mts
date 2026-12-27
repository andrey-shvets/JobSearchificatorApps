import angular from '@analogjs/vite-plugin-angular';
import { defineConfig } from 'vitest/config';

/**
 * Runs the component tests without `ng test`, so that Stryker can start Vitest itself. Used only for mutation tests.
 */
export default defineConfig({
  plugins: [angular({ tsconfig: 'tsconfig.spec.json' })],
  test: {
    globals: true,
    environment: 'jsdom',
    setupFiles: ['vitest.mutation.setup.ts'],
    include: ['src/**/*.spec.ts'],
  },
});
