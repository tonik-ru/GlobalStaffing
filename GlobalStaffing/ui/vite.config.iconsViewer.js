import { svelte } from '@sveltejs/vite-plugin-svelte';
import fg from 'fast-glob';
import { defineConfig } from 'vite';

let production = !process.env.ROLLUP_WATCH;
const ICON_FILES = fg.sync(['assets/content/icons/**/*.svg']);

let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

process.argv.forEach((val, index) => {
	if (val === "server") {
		serverMode = true;
		production = true;
	}
});

export default defineConfig({
	server: {
		port: 5555,
	},
	publicDir: false,
	build: {
		assetsDir: '',
        outDir: "iconsViewer/build",
		target: 'esnext',
		rollupOptions: {
			input: {
				bundle: "src/iconsViewer.ts",
			},
			output: {
				manualChunks: undefined,
				assetFileNames: (assetInfo) => {
					if (assetInfo.name === 'style.css') return 'bundle.css';
					return '[name].[ext]';
				},
				chunkFileNames: '[name]-[hash].js',
				entryFileNames: '[name].js'
			},
		},
		lib: {
			entry: "src/iconsViewer.ts",
			formats: ["es"],
    		name: 'bundle',
      		fileName: 'bundle'
		},
	},
	plugins: [
		svelte(),
	],
	define: {
		'process.env.ICON_FILES': JSON.stringify(ICON_FILES),
		'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode
	},
});
