import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

/**
 * Everything under /gw is forwarded to the Arngren gateway on :5000.
 * Using a single prefix keeps the API paths from colliding with client-side
 * routes such as /orders, and means the browser never makes a cross-origin call
 * in development.
 */
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/gw': {
        target: 'http://localhost:5000',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/gw/, ''),
      },
    },
  },
  build: {
    outDir: 'dist',
    sourcemap: true,
  },
});
