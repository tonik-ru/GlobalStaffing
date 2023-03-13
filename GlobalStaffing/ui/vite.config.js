import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import routify from '@roxi/routify/vite-plugin';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import autoprefixer from 'autoprefixer';
import { createHash } from 'crypto';
import cssnano from 'cssnano';
import dns from 'dns';
import { mdsvex } from 'mdsvex';
import fs from 'fs';
import path from 'path';
import postcssNesting from 'postcss-nesting';
import sveltePreprocess from 'svelte-preprocess';
import { defineConfig } from 'vite';
import { VitePWA } from 'vite-plugin-pwa';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { compilerIcons } from 'vite-plugin-svg-icons';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';
// import { dependencies } from './package.json';

dns.setDefaultResultOrder('verbatim'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const appVersion = process.env.npm_package_version;
const appVersionND = appVersion.replaceAll(".","")
let production = process.env.NODE_ENV === 'production';
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const ICONSSPRITESVERSION = 1007
const VENDORVERSION = 1007

function deleteOldSprites() {
	if (!production) return;
	fs.readdir('public', (err, files) => {
		if (err) return;
		files.forEach(file => {
			if (file.startsWith('sprites-')) {
				fs.unlinkSync(`public/${file}`);
			}
		});
	});
}

function deleteViteConfigBackups() {
	if (!production) return;
	fs.readdir(__dirname, (err, files) => {
		if (err) return;
		files = files.filter(file => file.startsWith('vite.config.js.timestamp-'));

		if (files.length < 2) return;
		files.slice(0, -1).forEach(file => {
			fs.unlinkSync(file);
		});
	});
}

function buildSprite() {
	const cache = new Map();
	compilerIcons(cache, null, {iconDirs: [path.resolve(process.cwd(), 'assets/content/icons')], symbolId: '[name]'}).then((response) => {
		fs.writeFile(production ? `public/sprites-${ICONSSPRITESVERSION}.svg` : 'assets/sprites.svg', `<svg xmlns="http://www.w3.org/2000/svg">${response.insertHtml}</svg>`, err => {
			if (err) {
			  	console.error(err);
			} else {
				console.log('Successfully write sprite file');
			}
		});
	}).catch(err => console.log(err));	
}

process.argv.forEach((val, index) => {
	if (val === 'server') {
		serverMode = true;
		production = true;
	}
});

// function bundleVendorChunks(deps) {
// 	let chunks = {};
// 	let bundle = [];
// 	Object.keys(deps).forEach((key) => {
// 		if (key !== "svelte-window-stores") {
// 			bundle.push(key);
// 		}
// 		// if (['react', 'react-router-dom', 'react-dom'].includes(key)) return;
// 		// chunks[key] = [key];
// 	});
// 	return bundle;
// }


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
		drop: production ? ['console', 'debugger'] : [],
	},
	plugins: [
		deleteOldSprites(),
		deleteViteConfigBackups(),
		buildSprite(),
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
					}
				}),
			],
			disableDependencyReinclusion: ['@roxi/routify'],
		}),
		viteStaticCopy({
			targets: [
				{preserveTimestamps: true,src: 'assets/content',dest: '../assets/'},
				{preserveTimestamps: true,src: 'assets/css',dest: '../assets/'},
				{preserveTimestamps: true,src: ['assets/ContentTheme/1/*/', 'assets/ContentTheme/1/!(webapp-theme.css)'], dest: '../build/ContentTheme/1'},
				{preserveTimestamps: true,src: ['assets/ContentTheme/2/*/', 'assets/ContentTheme/2/!(webapp-theme.css)'], dest: '../build/ContentTheme/2'},
				{preserveTimestamps: true,src: ['assets/ContentTheme/5/*/', 'assets/ContentTheme/5/!(webapp-theme.css)'], dest: '../build/ContentTheme/5'},
				{preserveTimestamps: true,src: ['assets/ContentTheme/6/*/', 'assets/ContentTheme/6/!(webapp-theme.css)'], dest: '../build/ContentTheme/6'},
				{preserveTimestamps: true,src: 'assets/ContentTheme/1/webapp-theme.css',dest: '../build/ContentTheme/1/',rename: `webapp-theme-${appVersionND}.css`},
				{preserveTimestamps: true,src: 'assets/ContentTheme/2/webapp-theme.css',dest: '../build/ContentTheme/2/',rename: `webapp-theme-${appVersionND}.css`},
				{preserveTimestamps: true,src: 'assets/ContentTheme/5/webapp-theme.css',dest: '../build/ContentTheme/5/',rename: `webapp-theme-${appVersionND}.css`},
				{preserveTimestamps: true,src: 'assets/ContentTheme/6/webapp-theme.css',dest: '../build/ContentTheme/6/',rename: `webapp-theme-${appVersionND}.css`},
			],
		}),
		VitePWA({
			srcDir: 'src',
			filename: 'sw.ts',
			outDir: 'public',
			manifestFilename: 'manifest.json',
			manifest: false,
			injectManifest: {
				globPatterns: ["**/*.{js,css,html}", "**/*sprites-*"],
				globIgnores: ["**\/node_modules\/**\/*", "**\/assets\/**\/*"]
			},
			strategies: 'injectManifest',
			devOptions: {
				enabled: false
			},
			workbox: {
				globPatterns: ["**/*.{js,css}"],
				globIgnores: ["**\/node_modules\/**\/*", "**\/assets\/**\/*"],
				navigateFallback: null,//production ? null  : "/index.html",
			}, 
		})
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
			},
			output: {
				manualChunks:  (id) => {
					if (id.includes("node_modules")) {
						if (id.includes("swiper")) {
							return "vendor-swiper";
						} else if (id.includes("cupertino")) {
							return "vendor-cupertino";
						}

						let vendorName = "vendor";
						if (id.includes("/node_modules/")) {
							vendorName = "vendor-" + id.split("/node_modules/")[1].split("/")[0];

						}
						return vendorName;
					}
				},
				// manualChunks: {
				// 	vendor: bundleVendorChunks(dependencies),
				//   },
				assetFileNames: (assetInfo) => {
					if (assetInfo.name === 'style.css') {
						return `bba-bundle-${appVersionND}.css`;
					}
					if (assetInfo.name === 'webapp-theme.css') { 
						return `webapp-theme-${appVersionND}.css`;
					}
					return '[name].[ext]';
				},
				// DON'T FUCKING UNCOMMENT THIS!!!!!!!!!!!
				// chunkFileNames: (chunk) => {
				// 	if (chunk.isDynamicEntry) {
				// 		const hash = createHash('md5')
				// 			.update(Object.values(chunk.modules).map(m => m.code).join())
				// 			.digest('hex')
				// 			.substring(0, 8);
				// 		return `[name]-${hash}.js`;
				// 	}
				// 	return `[name]-[hash].js`;
				// },
				chunkFileNames: (chunk) => {
					if (chunk.name.startsWith('vendor')) {
						return `[name]-${VENDORVERSION}.js`;
					}
					return `[name]-[hash].js`
				},
				entryFileNames: `[name].js`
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
		"__AppVersion__": appVersion,
		"__AppVersionND__": appVersionND,
		"__ICONSVERSION__" : ICONSSPRITESVERSION
	},
});