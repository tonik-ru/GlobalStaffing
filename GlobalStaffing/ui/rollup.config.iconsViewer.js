import svelte from 'rollup-plugin-svelte';
import commonjs from '@rollup/plugin-commonjs';
import resolve from '@rollup/plugin-node-resolve';
import livereload from 'rollup-plugin-livereload';
import { terser } from 'rollup-plugin-terser';
import sveltePreprocess from 'svelte-preprocess';
import typescript from '@rollup/plugin-typescript';
import del from 'rollup-plugin-delete';
import postcss from 'rollup-plugin-postcss';
import autoprefixer from 'autoprefixer';
import cssnano from 'cssnano';
import replace from '@rollup/plugin-replace';
import fg from 'fast-glob';

const production = !process.env.ROLLUP_WATCH;

const ICON_FILES = fg.sync(['public/content/icons/**/*.svg']);

function serve() {
	let server;

	function toExit() {
		if (server) server.kill(0);
	}

	return {
		writeBundle() {
			if (server) return;
			server = require('child_process').spawn('npm', ['run', 'start', '--', '--dev'], {
				stdio: ['ignore', 'inherit', 'inherit'],
				shell: true,
			});

			process.on('SIGTERM', toExit);
			process.on('exit', toExit);
		},
	};
}

export default [
	{
		input: 'src/iconsViewer.ts',
		output: {
			sourcemap: !production,
			format: 'esm',
			file: 'iconsViewer/build/bundle.js',
		},
		plugins: [
			svelte({
				preprocess: sveltePreprocess({
					sourceMap: false,
				}), //!production

				compilerOptions: {
					// enable run-time checks when not in production
					dev: !production,
					customElement: false,
				},
				onwarn: (warning, handler) => {
					const { code, frame } = warning;
					if (code === 'css-unused-selector') return;

					handler(warning);
				},
			}),
			postcss({
				extract: 'bundle.css',
				sourceMap: false,
				minimize: production,
				inject: false,
				plugins: [
					production ? autoprefixer() : '',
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
				],
			}),
			del({
				targets: ['iconsViewer/build/*.js', 'iconsViewer/build/*.map'],
				hook: 'buildStart',
			}),
			replace({
				'process.env.ICON_FILES': JSON.stringify(ICON_FILES),
				'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
				'process.env.DEVICE': JSON.stringify('desktop'),
				'process.env.PRODUCTION': production ? true : false,
			}),
			resolve({
				browser: true,
				dedupe: ['svelte'],
			}),
			commonjs(),
			typescript({
				sourceMap: !production,
				inlineSources: !production,
			}),
			!production && serve(),
			!production && livereload('iconsViewer'),
			production && terser(),
		],
		watch: {
			clearScreen: false,
		},
	},
];
