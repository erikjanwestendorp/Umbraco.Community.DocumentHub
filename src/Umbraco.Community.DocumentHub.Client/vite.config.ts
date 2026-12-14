/// <reference types="vitest/config" />
import { defineConfig } from "vite";

export default defineConfig({
  build: {
    lib: {
      entry: "src/bundle.manifests.ts",
      formats: ["es"],
      fileName: "umbraco-community-documenthub",
    },
    // Served by the Assets project as static web assets under /App_Plugins/DocumentHub
    outDir: "../Umbraco.Community.DocumentHub.Assets/wwwroot",
    emptyOutDir: true,
    sourcemap: true,
    rollupOptions: {
      external: [/^@umbraco/],
    },
  },
  test: {
    include: ["src/**/*.test.ts"],
    environment: "node",
  },
});
