import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { readFileSync } from 'node:fs';
import { defineConfig } from 'vitest/config';
import metadata from './package.json' with { type: 'json' };

const version = readFileSync(
  new URL('../Version.props', import.meta.url),
  'utf8',
).match(
  /<WireVantaProductVersion>(\d+\.\d+\.\d+)<\/WireVantaProductVersion>/,
)?.[1];
if (!version || metadata.version !== version) {
  throw new Error('The frontend package version must match Version.props.');
}

export default defineConfig({
  base: './',
  define: { __WIREVANTA_VERSION__: JSON.stringify(version) },
  plugins: [react(), tailwindcss()],
  test: { environment: 'jsdom', include: ['src/**/*.test.{ts,tsx}'] },
});
