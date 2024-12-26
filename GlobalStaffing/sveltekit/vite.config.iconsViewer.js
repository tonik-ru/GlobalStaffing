import { svelte } from '@sveltejs/vite-plugin-svelte';
import fg from 'fast-glob';
import { defineConfig } from 'vite';
import { resolve } from 'path';

const ICON_FILES = fg.sync(['src/assets/content/icons/**/*.svg']);

export default defineConfig({
	publicDir: false,
	resolve: {
		alias: {
			$lib: resolve(__dirname, './src/lib')
		}
	},
	build: {
		assetsDir: '',
		outDir: 'iconsViewer/build',
		target: 'esnext',
		rollupOptions: {
			input: {
				bundle: 'src/iconsViewer.ts'
			},
			output: {
				manualChunks: undefined,
				assetFileNames: (assetInfo) => {
					if (assetInfo.name === 'style.css') return 'bundle.css';
					return '[name].[ext]';
				},
				chunkFileNames: '[name]-[hash].js',
				entryFileNames: '[name].js'
			}
		},
		lib: {
			entry: 'src/iconsViewer.ts',
			formats: ['es'],
			name: 'bundle',
			fileName: 'bundle'
		}
	},
	plugins: [svelte()],
	define: {
		'process.env.ICON_FILES': JSON.stringify(ICON_FILES),
	}
});
