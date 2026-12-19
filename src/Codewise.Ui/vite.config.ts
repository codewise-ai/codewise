import { fileURLToPath, URL } from "node:url";

import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react-swc";
import { defineConfig, loadEnv } from "vite";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const codewiseUrl =
    env.VITE_CODEWISE_URL ||
    process.env.VITE_CODEWISE_URL ||
    "http://localhost:43127";

  return {
    plugins: [react(), tailwindcss()],

    resolve: {
      alias: {
        "@": fileURLToPath(new URL("./src", import.meta.url)),
      },
    },

    server: {
      host: "127.0.0.1",
      port: 5173,
      proxy: {
        "/api": codewiseUrl,
        "/graphql": codewiseUrl,
        "/mcp": codewiseUrl,
      },
    },

    build: {
      outDir: "dist",
      sourcemap: false,
      chunkSizeWarningLimit: 1000,
      rollupOptions: {
        output: {
          manualChunks: {
            router: ["react-router-dom"],
            state: ["zustand", "axios", "zod"],
            icons: ["lucide-react"],
          },
        },
      },
    },
  };
});
