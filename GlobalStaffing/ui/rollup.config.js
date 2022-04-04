import svelte from 'rollup-plugin-svelte';
import commonjs from '@rollup/plugin-commonjs';
import resolve from '@rollup/plugin-node-resolve';
import livereload from 'rollup-plugin-livereload';
import { terser } from 'rollup-plugin-terser';
import sveltePreprocess from 'svelte-preprocess';
import typescript from '@rollup/plugin-typescript';
// import css from 'rollup-plugin-css-only';
//import cleaner from 'rollup-plugin-cleaner';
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
		input: 'src/main.ts',
		output: {
			sourcemap: !production,
			format: 'esm', //iife // esm
			name: 'bba',
			//file: 'public/build/bundle.js'
			dir: 'public/build',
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
				//autoModules: true,
				extract: 'bba-bundle.css',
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
				targets: ['public/build/*.js', 'public/build/*.map'],
				hook: 'buildStart',
			}),
			replace({
				preventAssignment: true,
				'process.env.NODE_ENV': JSON.stringify('development'), // for tippy.js
				'process.env.DEVICE': JSON.stringify('desktop'),
				'process.env.PRODUCTION': production ? true : false,
			}),
			//cleaner({
			//	targets: [
			//	  'public/build/'
			//	]
			//}),
			// we'll extract any component CSS out into
			// a separate file - better for performance
			// css({ output: 'bundle.css' }),

			// Replaces through all app
			// ie       const mssg = process.env.isProd ? 'This is production mode' : 'not';
			// replace({
			// 	preventAssignment: true,
			// 	//FOO: 'bar',
			// 	// 2 level deep object should be stringify
			// 	process: JSON.stringify({
			// 	  env: {
			// 		isProd: production,
			// 	  }
			// 	}),
			//   }),

			// If you have external dependencies installed from
			// npm, you'll most likely need these plugins. In
			// some cases you'll need additional configuration -
			// consult the documentation for details:
			// https://github.com/rollup/plugins/tree/master/packages/commonjs
			resolve({
				browser: true,
				dedupe: ['svelte'],
			}),
			commonjs(),
			typescript({
				sourceMap: !production,
				inlineSources: !production,
			}),

			// In dev mode, call `npm run start` once
			// the bundle has been generated
			!production && serve(),

			// Watch the `public` directory and refresh the
			// browser on changes when not in production
			// !production && livereload('public'),

			// If we're building for production (npm run build
			// instead of npm run dev), minify
			production && terser(),
		],
		watch: {
			clearScreen: false,
		},
	},
	// {
	// 	input: 'src/iconsViewer.ts',
	// 	output: {
	// 		sourcemap: !production,
	// 		format: 'esm',
	// 		file: 'iconsViewer/build/bundle.js',
	// 	},
	// 	plugins: [
	// 		svelte({
	// 			preprocess: sveltePreprocess({
	// 				sourceMap: false,
	// 				postcss: true,
	// 			}), //!production

	// 			compilerOptions: {
	// 				// enable run-time checks when not in production
	// 				dev: !production,
	// 				customElement: false,
	// 			},
	// 			onwarn: (warning, handler) => {
	// 				const { code, frame } = warning;
	// 				if (code === 'css-unused-selector') return;

	// 				handler(warning);
	// 			},
	// 		}),
	// 		postcss({
	// 			extract: 'bundle.css',
	// 			sourceMap: false,
	// 			minimize: production,
	// 			inject: false,
	// 			plugins: [
	// 				production ? autoprefixer() : '',
	// 				cssnano({
	// 					preset: [
	// 						'default',
	// 						{
	// 							normalizeWhitespace: production,
	// 							minifyParams: production,
	// 							minifySelectors: production,
	// 							mergeLonghand: production,
	// 							uniqueSelectors: production,
	// 							discardComments: {
	// 								removeAll: production,
	// 							},
	// 						},
	// 					],
	// 				}),
	// 			],
	// 		}),
	// 		del({
	// 			targets: ['iconsViewer/build/*.js', 'iconsViewer/build/*.map'],
	// 			hook: 'buildStart',
	// 		}),
	// 		replace({
	// 			'process.env.ICON_FILES': JSON.stringify(ICON_FILES),
	// 		}),
	// 		resolve({
	// 			browser: true,
	// 			dedupe: ['svelte'],
	// 		}),
	// 		commonjs(),
	// 		typescript({
	// 			sourceMap: !production,
	// 			inlineSources: !production,
	// 		}),
	// 		!production && serve(),
	// 		!production && livereload('iconsViewer'),
	// 		production && terser(),
	// 	],
	// 	watch: {
	// 		clearScreen: false,
	// 	},
	// },
	{
		input: 'public/css/topCSS.js',
		output: {
			file: 'public/build/bba-bundle-top.css',
			format: 'esm',
		},
		plugins: [
			postcss({
				extract: true,
				minimize: production,
				sourceMap: false,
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
		],
	},
	{
		input: 'public/css/bottomCSS.js',
		output: {
			file: 'public/build/bba-bundle-bottom.css',
			format: 'esm',
		},
		plugins: [
			postcss({
				extract: true,
				minimize: production,
				sourceMap: false,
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
		],
	},
];
