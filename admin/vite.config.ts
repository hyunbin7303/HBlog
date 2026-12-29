import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

export default defineConfig({
  base: '/admin/',
  plugins: [react()],
  server: {
    port: 5173,
    proxy: { '/api': process.env.API_URL ?? 'http://localhost:8090' },
  },
  // The editor is large but loads only when an entry is opened.
  build: { chunkSizeWarningLimit: 900 },
  test: { environment: 'jsdom' },
});
