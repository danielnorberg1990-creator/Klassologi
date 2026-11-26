import { defineConfig } from "vite";

// Dev-servern proxyar /api till API:et (http://localhost:5286), så att cookies
// och CORS hålls enkla under utveckling.
export default defineConfig({
  server: {
    port: 5173,
    proxy: {
      "/api": {
        target: "http://localhost:5286",
        changeOrigin: true,
      },
    },
  },
});