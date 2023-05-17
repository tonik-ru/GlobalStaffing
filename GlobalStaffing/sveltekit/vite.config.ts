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

if (!production) {
	buildSprite();
}

let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const ICONSSPRITESVERSION = 1010;
// const VENDORVERSION = 1009;

function deleteOldSprites(): Plugin | undefined {
	if (!production) return;
	fs.readdir('./build/', (err, files) => {
		if (err) return;
		files.forEach((file) => {
			if (file.startsWith('sprites-')) {
				fs.unlinkSync(`./build/${file}`);
			}
		});
	});
	return;
}

function deleteFolderRecursive(path): Plugin | undefined {
	if (!production) return;
	if (fs.existsSync(path)) {
		fs.readdirSync(path).forEach(function (file) {
			const curPath = path + '/' + file;
			if (fs.lstatSync(curPath).isDirectory()) {
				// recurse
				deleteFolderRecursive(curPath);
			} else {
				// delete file
				fs.unlinkSync(curPath);
			}
		});
		fs.rmdirSync(path);
	}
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
	compilerIcons(cache, options, { iconDirs: [path.resolve(process.cwd(), 'src/assets/content/icons')], symbolId: '[name]' })
		.then((response: any) => {
			fs.writeFile(production ? `./build/sprites-${ICONSSPRITESVERSION}.svg` : 'src/assets/sprites.svg', `<svg xmlns="http://www.w3.org/2000/svg">${response.insertHtml}</svg>`, (err) => {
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
	// resolve: {
	// 	alias: {

	// 	}
	// },
	optimizeDeps: {
		include: ['svelte-qrcode/src/lib/qrcode/index.js']
	},
	esbuild: {
		drop: production ? ['console', 'debugger'] : []
	},
	build: {
		emptyOutDir: true
	},
	plugins: [
		deleteFolderRecursive('./build'),
		deleteViteConfigBackups(),
		sveltekit(),
		ViteWebfontDownload(['https://fonts.googleapis.com/css2?family=Noto+Sans:ital,wght@0,400;0,600;0,700;0,800;1,400&display=swap'], {
			injectAsStyleTag: true,
			async: true
		}),
		viteCommonjs(),
		viteStaticCopy({
			targets: [
				{ preserveTimestamps: true, src: './src/web.config', dest: './' },
				{ preserveTimestamps: true, src: './src/sw.js', dest: './' }, // auto destroying old sw.js for older clients that need to switch to service-worker.js file
				{ preserveTimestamps: true, src: 'src/assets/content', dest: './assets/' },
				{ preserveTimestamps: true, src: 'src/assets/css', dest: './assets/' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/1/*/', 'src/assets/ContentTheme/1/!(webapp-theme.css)'], dest: './ContentTheme/1' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/2/*/', 'src/assets/ContentTheme/2/!(webapp-theme.css)'], dest: './ContentTheme/2' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/5/*/', 'src/assets/ContentTheme/5/!(webapp-theme.css)'], dest: './ContentTheme/5' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/6/*/', 'src/assets/ContentTheme/6/!(webapp-theme.css)'], dest: './ContentTheme/6' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/7/*/', 'src/assets/ContentTheme/7/!(webapp-theme.css)'], dest: './ContentTheme/7' },
				{ preserveTimestamps: true, src: ['src/assets/ContentTheme/8/*/', 'src/assets/ContentTheme/8/!(webapp-theme.css)'], dest: './ContentTheme/8' },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/1/webapp-theme.css', dest: './ContentTheme/1/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/2/webapp-theme.css', dest: './ContentTheme/2/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/5/webapp-theme.css', dest: './ContentTheme/5/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/6/webapp-theme.css', dest: './ContentTheme/6/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/7/webapp-theme.css', dest: './ContentTheme/7/', rename: `webapp-theme-${appVersionND}.css` },
				{ preserveTimestamps: true, src: 'src/assets/ContentTheme/8/webapp-theme.css', dest: './ContentTheme/8/', rename: `webapp-theme-${appVersionND}.css` }
			]
		}),
		{
			name: 'postbuild-commands',
			closeBundle: async () => {
				deleteOldSprites();
				buildSprite();
			}
		}
	],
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
