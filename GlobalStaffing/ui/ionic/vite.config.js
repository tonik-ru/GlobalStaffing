import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import routify from '@roxi/routify/vite-plugin';
import { svelte } from '@sveltejs/vite-plugin-svelte';
import autoprefixer from 'autoprefixer';
import cssnano from 'cssnano';
import dns from 'dns';
import fs from 'fs';
import path from 'path';
import postcssNesting from 'postcss-nesting';
import sveltePreprocess from 'svelte-preprocess';
import { defineConfig } from 'vite';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { compilerIcons } from 'vite-plugin-svg-icons';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';

dns.setDefaultResultOrder('ipv4first'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const appVersion = 1.120705;
const appVersionND = 1120705;

let production = process.env.NODE_ENV === 'production';
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const ICONSVERSION = 1001

function buildSprite() {
	const cache = new Map();
	compilerIcons(cache, null, {iconDirs: [path.resolve(process.cwd(), '../assets/content/icons')], symbolId: '[name]'}).then((response) => {
		fs.writeFile(production ? `public/sprites-${ICONSVERSION}.svg` : 'public/assets/sprites.svg', `<svg xmlns="http://www.w3.org/2000/svg">${response.insertHtml}</svg>`, err => {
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

console.log(production);
console.log(serverMode);

export default defineConfig({
  	clearScreen: false,
  	optimizeDeps: { exclude: ["@roxi/routify", "@urql/svelte"] },
  	esbuild: {
		drop: production ? ['console', 'debugger'] : [],
	},
  	root: '',
	publicDir: false,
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
				assetFileNames: (assetInfo) => {
					if (assetInfo.name === 'style.css') {
						return `bba-bundle-${appVersionND}.css`;
					}
					if (assetInfo.name === 'webapp-theme.css') { 
						return `webapp-theme-${appVersionND}.css`;
					}
					return '[name].[ext]';
				},
				chunkFileNames: '[name]-[hash].js',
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
		'process.env.DEVICE': JSON.stringify('mobile'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		"__AppVersion__": appVersion,
		"__AppVersionND__": appVersionND,
		"__ICONSVERSION__" : ICONSVERSION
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
						build: { outDir: '/build' },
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
		viteStaticCopy({
			targets: [
				{preserveTimestamps: true,src: '../assets/content',dest: '../../src/assets/'},
				{preserveTimestamps: true,src: '../assets/css',dest: 'src/assets/'},
				{preserveTimestamps: true,src: '../assets/ContentTheme',dest: '../build/'},
				{preserveTimestamps: true,src: '../assets/ContentTheme/1/webapp-theme.css',dest: '../build/ContentTheme/1/',rename: `webapp-theme-${appVersionND}.css`},
				{preserveTimestamps: true,src: '../assets/ContentTheme/2/webapp-theme.css',dest: '../build/ContentTheme/2/',rename: `webapp-theme-${appVersionND}.css`},
				{preserveTimestamps: true,src: '../assets/ContentTheme/5/webapp-theme.css',dest: '../build/ContentTheme/5/',rename: `webapp-theme-${appVersionND}.css`},
			],
		}),
  	],
})
