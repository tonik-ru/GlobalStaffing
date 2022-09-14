import routify from '@roxi/routify/vite-plugin';
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import autoprefixer from 'autoprefixer';
import cssnano from 'cssnano';
import { resolve } from 'path'
import postcssNesting from 'postcss-nesting';
import sveltePreprocess from 'svelte-preprocess';
import { defineConfig } from 'vite'

const production = process.env.NODE_ENV === 'production';

export default defineConfig({
  	clearScreen: false,
  	optimizeDeps: { exclude: ["@roxi/routify", "@urql/svelte"] },
  	esbuild: {
		drop: production ? ['console', 'debugger'] : [],
	},
  	root: '',
	publicDir: 'src/assets',
  	build: {
		minify: false,
		outDir: 'public/build',
		assetsDir: 'assets',
		sourcemap: !production,
		target: 'modules',
		rollupOptions: {
			input: {
				main: 'src/main.ts',
			},
			output: {
				manualChunks: undefined,
				assetFileNames: (assetInfo) => {
					return '[name].[ext]';
				},
				chunkFileNames: '[name]-[hash].js',
				entryFileNames: `[name].js`,
			},
		},
		lib: {
			entry: 'src/main.ts',
			formats: ['es'],
			name: 'main',
			fileName: 'main',
		},
	},
  	define: {
    	'process.env.DEVICE': JSON.stringify('mobile'),
    	'process.env.PRODUCTION': production
  	},
	resolve: {
		alias: {
			$assets: resolve('./src/assets'),
		  	$components: resolve('./src/components'),
			  $pages: resolve('./src/pages'),
		  	$services: resolve('./src/services')
		}
	},
  	plugins: [
    	viteCommonjs(),
    	routify({
			clearRoutifyDir: !production,
			routesDir: 'src/pages',
			watch: !production,
			plugins: [
				{
					config: () => ({
						build: { outDir: 'public/build' },
					}),
				},
			],
		}),
    	svelte({
			extensions: ['.md', '.svelte'],
			preprocess: [
				sveltePreprocess({
					postcss: {
						plugins: [
							autoprefixer(),
							cssnano({
								preset: [
									'default',
									{
										normalizeWhitespace: production,
										minifyParams: production,
										minifySelectors: production,
										mergeLonghand: production,
										uniqueSelectors: production,
										discardComments: {
											removeAll: production,
										},
									},
								],
							}),
							postcssNesting(),
						],
					},
				}),
			],
			disableDependencyReinclusion: ['@roxi/routify'],
		}),
  	],
})
