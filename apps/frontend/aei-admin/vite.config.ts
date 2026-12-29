import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Área administrativa: servida em /admin/ (base + BrowserRouter basename)
// para espelhar as rotas da spec §3.3 (/admin/login, /admin/eleicoes…).
export default defineConfig({
  base: '/admin/',
  plugins: [react()],
  server: {
    port: 5174,
  },
  preview: {
    port: 5174,
  },
})
