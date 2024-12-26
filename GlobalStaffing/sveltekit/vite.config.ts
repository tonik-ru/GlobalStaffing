import { sentryVitePlugin } from "@sentry/vite-plugin";
import { sveltekit } from '@sveltejs/kit/vite';
import { defineConfig } from 'vitest/config';
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import dns from 'dns';
import fs from 'fs';
import path from 'path';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { compilerIcons } from 'vite-plugin-svg-icons';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';
import { themeBuildProcess } from './src/lib/services/misc/themes';
import domains from './domains.json';
import util from 'util';

dns.setDefaultResultOrder('verbatim'); // changes dev 127.0.0.1 to localhost -- dev recaptcha doesn't work with 127.0.0.1

const appVersion = process.env.npm_package_version;
const appVersionND = appVersion != undefined ? appVersion.replaceAll('.', '') : '';
let production = process.env.NODE_ENV === 'production';

if (!production) {
	buildSprite();
}

const cloudflareMode = typeof process.env.CF_PAGES !== 'undefined' || typeof process.env.GITHUB_ENV !== 'undefined' ? true : false;
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const buildPath = cloudflareMode ? './.svelte-kit/cloudflare' : './build';

// console.log(cloudflareMode);
// console.log(buildPath);

const ICONSSPRITESVERSION = 1014;

function deleteOldSprites(): Plugin | undefined {
	if (!production) return;
	fs.readdir(`${buildPath}/assets/`, (err, files) => {
		if (err) return;
		files.forEach((file) => {
			if (file.startsWith('sprites-')) {
				fs.unlinkSync(`${buildPath}/assets/${file}`);
			}
		});
	});
	return;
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
	console.log('build sprite');
	compilerIcons(cache, options, {
		iconDirs: [path.resolve(process.cwd(), 'src/assets/content/icons/icons')],
		symbolId: '[name]'
	})
		.then((response: any) => {
			fs.writeFile(production ? `${buildPath}/assets/sprites-${ICONSSPRITESVERSION}.svg` : 'src/assets/sprites.svg', `<svg xmlns="http://www.w3.org/2000/svg">${response.insertHtml}</svg>`, (err) => {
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

// { preserveTimestamps: true, src: './src/sw.js', dest: './' }, // auto destroying old sw.js for older clients that need to switch to service-worker.js file
const viteStaticCopyTargets: any[] = [
	{ preserveTimestamps: true, src: './src/web.config', dest: './' },
	{ preserveTimestamps: true, src: 'src/assets/content/flags', dest: './assets/content/' },
	{ preserveTimestamps: true, src: 'src/assets/content/images', dest: './assets/content/' },
	{ preserveTimestamps: true, src: 'src/assets/content/icons/icons', dest: './assets/content/icons/' },
	{ preserveTimestamps: true, src: 'src/assets/content/icons/nopack', dest: './assets/content/icons/' },
	{ preserveTimestamps: true, src: 'src/assets/css', dest: './assets/' }
];
viteStaticCopyTargets.push(...themeBuildProcess(appVersionND, domains));

export default defineConfig({
	clearScreen: false,
	server: {
		hmr:true,
		port: 5555,
		watch: {
			ignored: ['**/static/**', '**/src/assets/**']
		}
	},
	optimizeDeps: {
		include: ['nouislider/dist/nouislider.min.mjs']
	},
	esbuild: {
		// drop: production ? ['console', 'debugger'] : []
		drop: production ? [ 'debugger'] : []
	},
	build: {
        emptyOutDir: true,

        // rollupOptions: {
        // 	external: ['xml-js']
        // },
        chunkSizeWarningLimit: 1000,

        sourcemap: true
    },
	plugins: [
        deleteViteConfigBackups(),
        sveltekit(),
        ViteWebfontDownload(['https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,100..900;1,100..900&display=swap'], {
			injectAsStyleTag: true,
			async: true
		}),
        viteCommonjs(),
        viteStaticCopy({
			targets: viteStaticCopyTargets
		}),
        {
			name: 'postbuild-commands',
			closeBundle: async () => {
				deleteOldSprites();
				buildSprite();
			}
		},
        production ? sentryVitePlugin({
            org: "minting-dome",
            project: "javascript-svelte"
        }) : null
    ],
	ssr: {
		noExternal: ['imask', 'svelte-qrcode']
	},
	define: {
		'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		'process.env.__AppVersion__': appVersionND, // env.mjs fails if two dots, 2.0.0, so using dotless here as well
		'process.env.__AppVersionND__': appVersionND,
		'process.env.__ICONSVERSION__': ICONSSPRITESVERSION,
		'process.env.DOMAINS': JSON.stringify(domains)
	}
});


// function deleteFolderRecursive(path): Plugin | undefined {
// 	if (!production) return;
// 	if (fs.existsSync(path)) {
// 		fs.readdirSync(path).forEach(function (file) {
// 			const curPath = path + '/' + file;
// 			if (fs.lstatSync(curPath).isDirectory()) {
// 				// recurse
// 				deleteFolderRecursive(curPath);
// 			} else {
// 				// delete file
// 				fs.unlinkSync(curPath);
// 			}
// 		});
// 		fs.rmdirSync(path);
// 	}
// 	return;
// }