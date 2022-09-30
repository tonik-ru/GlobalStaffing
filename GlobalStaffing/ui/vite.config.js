import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import routify from '@roxi/routify/vite-plugin';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import autoprefixer from 'autoprefixer';
import cssnano from 'cssnano';
import path from 'path';
import postcssNesting from 'postcss-nesting';
import preprocess from 'svelte-preprocess';
import { defineConfig } from 'vite';
import { createSvgIconsPlugin } from 'vite-plugin-svg-icons';
import { mdsvex } from 'mdsvex';
import sveltePreprocess from 'svelte-preprocess';
import dns from 'dns';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { VitePWA } from 'vite-plugin-pwa';

dns.setDefaultResultOrder('verbatim'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const appVersion = process.env.npm_package_version;
let production = process.env.NODE_ENV === 'production';
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

process.argv.forEach((val, index) => {
	if (val === 'server') {
		serverMode = true;
		production = true;
	}
});

console.warn("REMINDER: UPDATE VERSION in package and index.html!")
console.log(production);
console.log(serverMode);
export default defineConfig({
	clearScreen: false,
	server: {
		port: 5555,
	},
	optimizeDeps: {
		include: ['svelte-qrcode/src/lib/qrcode/index.js'],
	},
	esbuild: {
		// drop: production ? ['console', 'debugger'] : [],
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
		svelte({
			extensions: ['.md', '.svelte'],
			preprocess: [
				mdsvex({ extension: 'md' }),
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
		createSvgIconsPlugin({
			iconDirs: [path.resolve(process.cwd(), 'assets/content/icons')], // Specify the icon folder to be cached
			symbolId: '[name]', // Specify symbolId format
		}),
		viteStaticCopy({
			targets: [
				{
					preserveTimestamps: true,
					src: 'assets',
					dest: '../',
				},
			],
		}),
		VitePWA({
			srcDir: 'src',
			injectRegister: "auto",
			filename: 'sw.ts',
			outDir: 'public',
			manifestFilename: 'manifest.json',
			registerType: 'prompt',
			manifest: false,
			injectManifest: false,
			strategies: 'injectManifest',
			devOptions: {
				enabled: false,
				type: production ? "classic" : "module"
			},
			workbox: {
				// globPatterns: ['**/*.{js,css,html}'],
				globIgnores: ["**\/node_modules\/**\/*"],
				navigateFallback: null,//production ? null  : "/index.html",
				cleanupOutdatedCaches: true,
				cacheId: appVersion,
				skipWaiting: false, // observer this as warning are given here https://web.dev/service-worker-lifecycle/#skip_the_waiting_phase
				// runtimeCaching: [
				// 	{
				// 		urlPattern: /(.*?)\.(js|css|ts)/, // js /css /ts Static resource cache 
				// 		handler: 'CacheFirst',
				// 		options: {
				// 		  cacheName: appVersion + '-critical',
				// 		},
				// 	  },
				// 	  {
				// 		urlPattern: /(.*?)\.(png|jpe?g|svg|gif|bmp|psd|tiff|tga|eps)/, //  Image caching 
				// 		handler: 'StaleWhileRevalidate',
				// 		options: {
				// 		  cacheName: 'image-cache',
				// 		},
				// 	  },
				// 	// {
				// 	// 	urlPattern: ({ request }) => request.destination === 'image',
				// 	// 	handler: 'CacheFirst',
				// 	// 	options: {
				// 	// 		cacheName: 'images-cache',
				// 	// 		expiration: {
				// 	// 			maxEntries: 30,
				// 	// 		},
				// 	// 	},
				// 	// }
				// ]
			}, 
		}),
		// VitePWA({
		// 	strategies: 'injectManifest',
		// 	srcDir: 'src',
		// 	outDir: 'public',
		// 	filename: 'bba-sw.ts',
		// 	devOptions: {
        //         enabled: true,
        //         type: 'module'
        //     }
		//   })
	],
	root: '',
	publicDir: false,
	assetsDir: 'assets', // is needed for fonts plugin to not error on dev server
	build: {
		minify: production,
		outDir: 'public/build',
		assetsDir: 'assets',
		sourcemap: !production,
		target: 'esnext',
		rollupOptions: {
			input: {
				main: 'src/main.ts',
				// "bba-bundle-top": "assets/css/topCSS.js",
				// "bba-bundle-bottom": "assets/css/bottomCSS.js",
			},
			output: {
				manualChunks: undefined,
				assetFileNames: (assetInfo) => {
					if (assetInfo.name === 'style.css') return 'bba-bundle.css';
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
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		"__AppVersion__": appVersion
	},
});