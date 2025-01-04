import { sentryVitePlugin } from "@sentry/vite-plugin";
import { sveltekit } from '@sveltejs/kit/vite';
import { defineConfig } from 'vitest/config';
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import dns from 'dns';
import fs from 'fs';
import path from 'path';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { ViteWebfontDownload } from 'vite-plugin-webfont-dl';
import { themeBuildProcess } from './src/lib/services/misc/themes';
import domains from './domains.json';
import util from 'util';
import type { Plugin } from 'vite';

dns.setDefaultResultOrder('verbatim');

const appVersion = process.env.npm_package_version;
const appVersionND = appVersion != undefined ? appVersion.replaceAll('.', '') : '';
let production = process.env.NODE_ENV === 'production';

const cloudflareMode = typeof process.env.CF_PAGES !== 'undefined' || typeof process.env.GITHUB_ENV !== 'undefined' ? true : false;
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!

const buildPath = cloudflareMode ? './.svelte-kit/cloudflare' : './build';

const ICONSSPRITESVERSION = 1015;

// Custom SVG sprite generation plugin
function svgSpritePlugin(): Plugin {
	// Function to generate sprites
	async function generateSprites(baseIconDir: string, outputPath: string, server?: any) {
		try {
			console.log('Generating sprites...');
			// Function to recursively get all SVG files from a directory
			async function getAllSvgFiles(dir: string): Promise<{path: string, name: string}[]> {
				const entries = await fs.promises.readdir(dir, { withFileTypes: true });
				const files = await Promise.all(entries.map(async (entry) => {
					const res = path.resolve(dir, entry.name);
					if (entry.isDirectory()) {
						return await getAllSvgFiles(res);
					} else if (entry.name.endsWith('.svg')) {
						// Get relative path from icons directory for the ID
						const relativePath = path.relative(baseIconDir, res);
						// Convert path separators to forward slashes and remove .svg
						const symbolId = relativePath.replace(/\\/g, '/').replace('.svg', '');
						return [{
							path: res,
							name: symbolId
						}];
					}
					return [];
				}));
				return files.flat();
			}

			// Get all SVG files from both icons and nopack directories
			const svgFiles = await getAllSvgFiles(baseIconDir);
			
			console.log(`Found ${svgFiles.length} SVG files to process`);
			
			let spriteContent = '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink">';
			
			for (const file of svgFiles) {
				const content = await fs.promises.readFile(file.path, 'utf-8');
				
				// Extract viewBox from original SVG if it exists
				const viewBoxMatch = content.match(/viewBox=["']([^"']+)["']/);
				const viewBox = viewBoxMatch ? ` viewBox="${viewBoxMatch[1]}"` : '';
				
				// Extract preserveAspectRatio if it exists
				const preserveAspectRatioMatch = content.match(/preserveAspectRatio=["']([^"']+)["']/);
				const preserveAspectRatio = preserveAspectRatioMatch ? ` preserveAspectRatio="${preserveAspectRatioMatch[1]}"` : '';
				
				// Get the content between opening and closing SVG tags
				const svgContentMatch = content.match(/<svg[^>]*>([\s\S]*?)<\/svg>/);
				if (!svgContentMatch) {
					console.warn(`Warning: Could not parse SVG content for ${file.path}`);
					continue;
				}
				
				const innerContent = svgContentMatch[1]
					.replace(/<title>.*?<\/title>/g, '') // Remove title tags
					.replace(/<desc>.*?<\/desc>/g, '') // Remove desc tags
					.trim();
				
				const symbolContent = `<symbol id="${file.name}"${viewBox}${preserveAspectRatio}>${innerContent}</symbol>`;
				spriteContent += symbolContent;
			}
			
			spriteContent += '</svg>';
			
			// Write the sprite file
			await fs.promises.writeFile(outputPath, spriteContent);
			console.log(`Successfully generated sprite file at ${outputPath} with ${svgFiles.length} icons`);

			// Trigger HMR update if server is available
			if (server?.ws) {
				server.ws.send({
					type: 'full-reload'
				});
			}
		} catch (err) {
			console.error('Error generating sprite file:', err);
		}
	}

	return {
		name: 'vite-plugin-svg-sprite',
		enforce: 'post', // Run after other plugins

		// Run on server start
		async buildStart() {
			if (!production) {
				const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');
				const outputPath = path.resolve(process.cwd(), 'src/assets/sprites.svg');
				console.log('Generating initial sprites on dev server start...');
				await generateSprites(baseIconDir, outputPath);
			}
		},

		configureServer(server) {
			if (production) return;

			const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');
			const outputPath = path.resolve(process.cwd(), 'src/assets/sprites.svg');

			// Watch the icons directories
			const iconDirs = [
				path.resolve(process.cwd(), 'src/assets/content/icons/icons')
			];

			// Watch for changes
			iconDirs.forEach(dir => {
				if (!fs.existsSync(dir)) return;

				const watcher = fs.watch(dir, { recursive: true }, async (eventType, filename) => {
					if (filename && filename.endsWith('.svg')) {
						console.log(`Detected change in SVG file: ${filename}`);
						// Add a small delay to ensure file operations are complete
						setTimeout(async () => {
							try {
								// Check if the file exists before regenerating
								const filePath = path.join(dir, filename);
								if (fs.existsSync(filePath)) {
									console.log(`Regenerating sprites for new/modified file: ${filePath}`);
									await generateSprites(baseIconDir, outputPath, server);
								} else {
									console.log(`File ${filePath} no longer exists, skipping regeneration`);
								}
							} catch (err) {
								console.error('Error during sprite regeneration:', err);
							}
						}, 500); // Increased delay to ensure file is fully written
					}
				});

				// Clean up watcher on server close
				if (server.httpServer) {
					server.httpServer.on('close', () => {
						watcher.close();
					});
				}
			});
		},

		async closeBundle() {
			if (!production) return;

			try {
				// First delete old sprite files
				const assetsDir = path.resolve(process.cwd(), cloudflareMode ? '.svelte-kit/cloudflare/assets' : 'build/assets');
				if (fs.existsSync(assetsDir)) {
					const files = await fs.promises.readdir(assetsDir);
					for (const file of files) {
						if (file.startsWith('sprites-') && file !== `sprites-${ICONSSPRITESVERSION}.svg`) {
							await fs.promises.unlink(path.join(assetsDir, file));
						}
					}
				}

				const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');
				const outputPath = path.resolve(assetsDir, `sprites-${ICONSSPRITESVERSION}.svg`);

				// Function to recursively get all SVG files from a directory
				async function getAllSvgFiles(dir: string): Promise<{path: string, name: string}[]> {
					const entries = await fs.promises.readdir(dir, { withFileTypes: true });
					const files = await Promise.all(entries.map(async (entry) => {
						const res = path.resolve(dir, entry.name);
						if (entry.isDirectory()) {
							return await getAllSvgFiles(res);
						} else if (entry.name.endsWith('.svg')) {
							// Get relative path from icons directory for the ID
							const relativePath = path.relative(baseIconDir, res);
							// Convert path separators to forward slashes and remove .svg
							const symbolId = relativePath.replace(/\\/g, '/').replace('.svg', '');
							return [{
								path: res,
								name: symbolId
							}];
						}
						return [];
					}));
					return files.flat();
				}

				// Ensure output directory exists
				await fs.promises.mkdir(assetsDir, { recursive: true });

				// Get all SVG files from both icons and nopack directories
				const svgFiles = await getAllSvgFiles(baseIconDir);
				
				console.log(`Found ${svgFiles.length} SVG files to process`);
				
				let spriteContent = '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink">';
				
				for (const file of svgFiles) {
					const content = await fs.promises.readFile(file.path, 'utf-8');
					
					// Extract viewBox from original SVG if it exists
					const viewBoxMatch = content.match(/viewBox=["']([^"']+)["']/);
					const viewBox = viewBoxMatch ? ` viewBox="${viewBoxMatch[1]}"` : '';
					
					// Extract preserveAspectRatio if it exists
					const preserveAspectRatioMatch = content.match(/preserveAspectRatio=["']([^"']+)["']/);
					const preserveAspectRatio = preserveAspectRatioMatch ? ` preserveAspectRatio="${preserveAspectRatioMatch[1]}"` : '';
					
					// Get the content between opening and closing SVG tags
					const svgContentMatch = content.match(/<svg[^>]*>([\s\S]*?)<\/svg>/);
					if (!svgContentMatch) {
						console.warn(`Warning: Could not parse SVG content for ${file.path}`);
						continue;
					}
					
					const innerContent = svgContentMatch[1]
						.replace(/<title>.*?<\/title>/g, '') // Remove title tags
						.replace(/<desc>.*?<\/desc>/g, '') // Remove desc tags
						.trim();
					
					const symbolContent = `<symbol id="${file.name}"${viewBox}${preserveAspectRatio}>${innerContent}</symbol>`;
					spriteContent += symbolContent;
				}
				
				spriteContent += '</svg>';
				
				// Write the sprite file directly to the final location
				await fs.promises.writeFile(outputPath, spriteContent);
				console.log(`Successfully generated sprite file at ${outputPath} with ${svgFiles.length} icons`);
			} catch (err) {
				console.error('Error generating sprite file:', err);
				throw err;
			}
		}
	};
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
	return;
}

process.argv.forEach((val) => {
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
		hmr: true,
		port: 5555,
		watch: {
			ignored: ['**/static/**', '**/src/assets/**']
		}
	},
	optimizeDeps: {
		include: ['nouislider/dist/nouislider.min.mjs']
	},
	esbuild: {
		drop: production ? ['debugger'] : []
	},
	build: {
		emptyOutDir: true,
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
		svgSpritePlugin(),
		{
			name: 'postbuild-commands',
			closeBundle: async () => {
				// Removed deleteOldSprites() call since it's now handled in svgSpritePlugin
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
		'process.env.NODE_ENV': JSON.stringify('development'),
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		'process.env.__AppVersion__': appVersionND,
		'process.env.__AppVersionND__': appVersionND,
		'process.env.__ICONSVERSION__': ICONSSPRITESVERSION,
		'process.env.DOMAINS': JSON.stringify(domains)
	}
});