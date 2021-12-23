import { defineConfig } from 'vite'
import { getAliases } from 'vite-aliases'
import { svelte } from '@sveltejs/vite-plugin-svelte';
import replace from '@rollup/plugin-replace';

const aliases = getAliases();
const preprocess = require('svelte-preprocess')

const production = !process.env.ROLLUP_WATCH;

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [
    svelte({ preprocess: preprocess() }), 
    replace({
      'process.env.DEVICE': JSON.stringify('mobile'),
      'process.env.PRODUCTION': production
    })],
  publicDir: './assets/',
  build: {
    outDir: './public/'
  },
  resolve: {
    alias: aliases
  },
  optimizeDeps: { exclude: ["@roxi/routify", "@urql/svelte"] },
})
