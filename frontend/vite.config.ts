import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

//W trybie dev zapytania /api idą do API uruchomionego lokalnie (dotnet run -> :5080)
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/swagger': 'http://localhost:5080',
    },
  },
})
