import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import routify from '@roxi/routify/vite-plugin';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import autoprefixer from 'autoprefixer';
import cssnano from 'cssnano';
import dns from 'dns';
import path from 'path';
import postcssNesting from 'postcss-nesting';
import sveltePreprocess from 'svelte-preprocess';
import { defineConfig } from 'vite';
import { createSvgIconsPlugin } from 'vite-plugin-svg-icons';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';

dns.setDefaultResultOrder('verbatim'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const production = process.env.NODE_ENV === 'production';
const serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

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
		'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
		'process.env.DEVICE': JSON.stringify('mobile'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
  	},
	resolve: {
		alias: {
			$assets: path.resolve('./src/assets'),
		  	$components: path.resolve('./src/components'),
			$pages: path.resolve('./src/pages'),
		  	$services: path.resolve('./src/services')
		}
	},
  	plugins: [
		ViteWebfontDownload(['https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,400;0,600;0,700;0,800;1,400&display=swap'], {
			injectAsStyleTag: true,
			async: true,
		}),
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
		createSvgIconsPlugin({
			iconDirs: [path.resolve(process.cwd(), '../assets/content/icons')], // Specify the icon folder to be cached
			symbolId: '[name]', // Specify symbolId format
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
