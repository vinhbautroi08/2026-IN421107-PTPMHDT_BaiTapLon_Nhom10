import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react()],
  // Chuyển /api và /dev sang backend để không phải cấu hình CORS
  server: { proxy: { '/api': 'http://localhost:5000', '/dev': 'http://localhost:5000' } },
});
