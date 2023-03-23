import { sveltekit } from '@sveltejs/kit/vite';
import type { UserConfig, Plugin } from 'vite';
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
// import autoprefixer from 'autoprefixer';
// import cssnano from 'cssnano';
import dns from 'dns';
import fs from 'fs';
import path from 'path';
// import postcssNesting from 'postcss-nesting';
// import { VitePWA } from 'vite-plugin-pwa';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { compilerIcons } from 'vite-plugin-svg-icons';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';

dns.setDefaultResultOrder('verbatim'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const appVersion = process.env.npm_package_version;
const appVersionND = appVersion != undefined ? appVersion.replaceAll('.', '') : '';
let production = process.env.NODE_ENV === 'production';

let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const ICONSSPRITESVERSION = 1007;
const VENDORVERSION = 1007;

function deleteOldSprites(): Plugin | undefined {
	if (!production) return;
	fs.readdir('.svelte-kit/output/client', (err, files) => {
		if (err) return;
		files.forEach((file) => {
			if (file.startsWith('sprites-')) {
				fs.unlinkSync(`.svelte-kit/output/client/${file}`);
			}
		});
	});
}

function deleteViteConfigBackups(): Plugin | undefined {
	if (!production) return;
	fs.readdir(__dirname, (err, files) => {
		if (err) return;
		files = files.filter((file) => file.startsWith('vite.config.js.timestamp-'));

		if (files.length < 2) return;
		files.slice(0, -1).forEach((file) => {
			fs.unlinkSync(file);
		});
	});
}

function buildSprite(): Plugin | undefined {
	const cache = new Map();
	const options: any = {};
	compilerIcons(cache, options, { iconDirs: [path.resolve(process.cwd(), 'src/assets/content/icons')], symbolId: '[name]' })
		.then((response: any) => {
			fs.writeFile(production ? `build/sprites-${ICONSSPRITESVERSION}.svg` : 'src/assets/sprites.svg', `<svg xmlns="http://www.w3.org/2000/svg">${response.insertHtml}</svg>`, (err) => {
				if (err) {
					console.error(err);
					return;
				} else {
					console.log('Successfully write sprite file');
					return;
				}
			});
		})
		.catch((err: any) => console.log(err));
	return;
}

process.argv.forEach((val, index) => {
	if (val === 'server') {
		serverMode = true;
		production = true;
	}
});

const config: UserConfig = {
	clearScreen: false,
	server: {
		port: 5555
	},
	optimizeDeps: {
		include: ['svelte-qrcode/src/lib/qrcode/index.js']
	},
	esbuild: {
		drop: production ? ['console', 'debugger'] : []
	},
	plugins: [
		sveltekit(),
		deleteOldSprites(),
		deleteViteConfigBackups(),
		buildSprite(),
		ViteWebfontDownload(['https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,400;0,600;0,700;0,800;1,400&display=swap'], {
			injectAsStyleTag: true,
			async: true
		}),
		viteCommonjs(),
		// routify({
		// 	clearRoutifyDir: !production,
		// 	routesDir: 'src/pages',
		// 	watch: !production,
		// 	plugins: [
		// 		{
		// 			config: () => ({
		// 				build: { outDir: 'public/build' }
		// 			})
		// 		}
		// 	]
		// }),
		// svelte({
		// 	extensions: ['.md', '.svelte'],
		// 	preprocess: [
		// 		sveltePreprocess({
		// 			postcss: {
		// 				plugins: [
		// 					autoprefixer(),
		// 					cssnano({
		// 						preset: [
		// 							'default',
		// 							{
		// 								normalizeWhitespace: production,
		// 								minifyParams: production,
		// 								minifySelectors: production,
		// 								mergeLonghand: production,
		// 								uniqueSelectors: production,
		// 								discardComments: {
		// 									removeAll: production
		// 								}
		// 							}
		// 						]
		// 					}),
		// 					postcssNesting()
		// 				]
		// 			}
		// 		})
		// 	],
		// 	disableDependencyReinclusion: ['@roxi/routify']
		// }),
		viteStaticCopy({
			targets: [
				{ preserveTimestamps: true, src: 'src/assets/content', dest: './assets/' },
				{ preserveTimestamps: true, src: 'src/assets/css', dest: './assets/' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/1/*/', 'src/assets/ContentTheme/1/!(webapp-theme.css)'], dest: './ContentTheme/1' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/2/*/', 'src/assets/ContentTheme/2/!(webapp-theme.css)'], dest: './ContentTheme/2' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/5/*/', 'src/assets/ContentTheme/5/!(webapp-theme.css)'], dest: './ContentTheme/5' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/6/*/', 'src/assets/ContentTheme/6/!(webapp-theme.css)'], dest: './ContentTheme/6' },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/1/webapp-theme.css', dest: './ContentTheme/1/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/2/webapp-theme.css', dest: './ContentTheme/2/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/5/webapp-theme.css', dest: './ContentTheme/5/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/6/webapp-theme.css', dest: './ContentTheme/6/', rename: `webapp-theme-${appVersionND}.css` }
			]
		})
		// VitePWA({
		// 	srcDir: 'src',
		// 	filename: 'sw.ts',
		// 	outDir: 'public',
		// 	manifestFilename: 'manifest.json',
		// 	manifest: false,
		// 	injectManifest: {
		// 		globPatterns: ['**/*.{js,css,html}', '**/*sprites-*'],
		// 		globIgnores: ['**/node_modules/**/*', '**/assets/**/*']
		// 	},
		// 	strategies: 'injectManifest',
		// 	devOptions: {
		// 		enabled: false
		// 	},
		// 	workbox: {
		// 		globPatterns: ['**/*.{js,css}'],
		// 		globIgnores: ['**/node_modules/**/*', '**/assets/**/*'],
		// 		navigateFallback: null //production ? null  : "/index.html",
		// 	}
		// })
	],
	// build: {
	// 	sourcemap: true,
	// 	rollupOptions: {
	// 		output: {
	// 			sourcemap: true
	// 		}
	// 	}
	// },
	// build: {
	// 	rollupOptions: {
	// 		output: {
	// 			assetFileNames(chunkInfo) {
	// 				if (chunkInfo.name === 'style.css') {
	// 					return `bba-bundle-${appVersionND}.css`;
	// 				}
	// 				if (chunkInfo.name === 'webapp-theme.css') {
	// 					return `webapp-theme-${appVersionND}.css`;
	// 				}
	// 				return '[name].[ext]';
	// 			}
	// 		}
	// 	}
	// },
	// root: '',
	// publicDir: false,
	// assetsDir: 'assets', // is needed for fonts plugin to not error on dev server
	// build: {
	// 	minify: production,
	// 	// outDir: 'public/build',
	// 	assetsDir: 'assets',
	// 	sourcemap: !production,
	// 	target: 'esnext',
	// 	rollupOptions: {
	// 		// input: {
	// 		// 	main: 'src/main.ts'
	// 		// },
	// 		output: {
	// 			manualChunks: (id) => {
	// 				if (id.includes('node_modules')) {
	// 					if (id.includes('swiper')) {
	// 						return 'vendor-swiper';
	// 					} else if (id.includes('cupertino')) {
	// 						return 'vendor-cupertino';
	// 					}

	// 					let vendorName = 'vendor';
	// 					if (id.includes('/node_modules/')) {
	// 						vendorName = 'vendor-' + id.split('/node_modules/')[1].split('/')[0];
	// 					}
	// 					return vendorName;
	// 				}
	// 			}
	// 		}
	// 	},
	// 	lib: {
	// 		entry: 'src/main.ts',
	// 		formats: ['es'],
	// 		name: 'main',
	// 		fileName: 'main'
	// 	}
	// },
	test: {
		include: ['src/**/*.{test,spec}.{js,ts}']
	},
	ssr: {
		noExternal: ['imask']
	},
	define: {
		'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		__AppVersion__: appVersionND, // env.mjs fails if two dots, 2.0.0, so using dotless here as well
		__AppVersionND__: appVersionND,
		__ICONSVERSION__: ICONSSPRITESVERSION
	}
};

export default config;
