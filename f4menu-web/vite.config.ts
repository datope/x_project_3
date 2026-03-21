import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 8080,
    host: '0.0.0.0',
    allowedHosts: ['.up.railway.app', 'localhost', '127.0.0.1'],
    strictPort: true,
  },
  preview: {
    port: 8080,
    host: '0.0.0.0',
    allowedHosts: ['.up.railway.app', 'localhost', '127.0.0.1'],
    strictPort: true,
  },
});
