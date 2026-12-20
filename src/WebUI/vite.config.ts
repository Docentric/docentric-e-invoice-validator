import { defineConfig } from "vite";
import react from "@vitejs/plugin-react-swc";
import path from "path";

// https://vitejs.dev/config/
export default defineConfig(() => ({
  server: {
    // Listen on the loopback interface only. "::" exposes the dev server to the network.
    host: "localhost",
    port: 5173,
    strictPort: true,
    proxy: {
      "/api": {
        target: 'https://localhost:57456',
        changeOrigin: true,
        secure: false,      // if you use a self-signed dev cert
      },
      "/openapi/v1.json": {
        target: 'https://localhost:57456',
        changeOrigin: true,
        secure: false,      // if you use a self-signed dev cert
      }
    },
  },
  plugins: [react()],
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
    },
  },
}));
