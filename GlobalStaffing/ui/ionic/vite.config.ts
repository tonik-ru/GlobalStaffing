import { defineConfig } from 'vite'
import { getAliases } from 'vite-aliases'
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import replace from '@rollup/plugin-replace';
import { svelte } from '@sveltejs/vite-plugin-svelte';

const aliases = getAliases();
const preprocess = require('svelte-preprocess')

const production = !process.env.ROLLUP_WATCH;

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [
    replace({
      'process.env.DEVICE': JSON.stringify('mobile'),
      'process.env.PRODUCTION': production
    }),
    svelte({ preprocess: preprocess() }), 
    viteCommonjs()
  ],
  publicDir: './assets/',
  build: {
    outDir: './public/'
  },
  resolve: {
    alias: aliases
  },
  optimizeDeps: { exclude: ["@roxi/routify", "@urql/svelte"] },
})
