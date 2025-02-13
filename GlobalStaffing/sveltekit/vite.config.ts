import { sentryVitePlugin } from '@sentry/vite-plugin';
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

const ICONSSPRITESVERSION = 1024;
let rebuildAdditionals = true;
const appVersion = process.env.npm_package_version;
const appVersionND = appVersion != undefined ? appVersion.replaceAll('.', '') : '';
let production = process.env.NODE_ENV === 'production';
const cloudflareMode = typeof process.env.CF_PAGES !== 'undefined' || typeof process.env.GITHUB_ENV !== 'undefined' ? true : false;
let serverMode = false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com // will also set PRODUCTION to TRUE!
const buildPath = cloudflareMode ? './.svelte-kit/cloudflare' : './build';

// Custom SVG sprite generation plugin
function svgSpritePlugin(): Plugin {
	// Generate a random string for scoping
	function generateScopeId(): string {
		return Math.random().toString(36).substring(2, 8); // 6 char random string
	}

	// Shared function to generate sprite content
	async function generateSpriteContent(svgFiles: { path: string; name: string }[]): Promise<string> {
		let spriteContent = '<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink">';
	  
		for (const file of svgFiles) {
		  const content = await fs.promises.readFile(file.path, 'utf-8');
		  const scopeId = generateScopeId();
	  
		  // Extract viewBox and preserveAspectRatio
		  const viewBoxMatch = content.match(/viewBox=["']([^"']+)["']/);
		  const viewBox = viewBoxMatch ? ` viewBox="${viewBoxMatch[1]}"` : '';
	  
		  const preserveAspectRatioMatch = content.match(/preserveAspectRatio=["']([^"']+)["']/);
		  const preserveAspectRatio = preserveAspectRatioMatch ? ` preserveAspectRatio="${preserveAspectRatioMatch[1]}"` : '';
	  
		  // Get the inner content of the SVG (ignoring XML declarations)
		  const svgContentMatch = content.replace(/^<\?xml[^>]*>\s*/i, '').match(/<svg[^>]*>([\s\S]*?)<\/svg>/);
		  if (!svgContentMatch) {
			console.warn(`Warning: Could not parse SVG content for ${file.path}`);
			continue;
		  }
	  
		  // Extract any <defs> (we will remove any nested <style> tags inside defs)
		  const defsMatch = content.match(/<defs[^>]*>([\s\S]*?)<\/defs>/);
	  
		  // Extract the <style> block (if any)
		  const styleMatch = content.match(/<style[^>]*>([\s\S]*?)<\/style>/);
		  // Build a map of CSS rules from class selectors to their declaration strings.
		  const cssRules: Record<string, string> = {};
		  if (styleMatch) {
			const styleContent = styleMatch[1];
			const ruleRegex = /\.([\w-]+)\s*\{([^}]+)\}/g;
			let rule;
			while ((rule = ruleRegex.exec(styleContent)) !== null) {
			  const className = rule[1].trim();
			  const declarations = rule[2].trim(); // e.g., "fill:#000;stroke:none;"
			  cssRules[className] = declarations;
			}
		  }
	  
		  // Start building the symbol
		  let symbolContent = `<symbol id="${file.name}"${viewBox}${preserveAspectRatio}>`;
	  
		  // If defs exist, remove any <style> tags inside them and add to the symbol.
		  if (defsMatch) {
			let defsContent = defsMatch[1].replace(/<style[\s\S]*?<\/style>/g, '').trim();
			// Update URL references within defs (scope IDs)
			const idsInDefs = new Set<string>();
			defsContent.replace(/id="([^"]+)"/g, (_, id) => {
			  idsInDefs.add(id);
			  return '';
			});
			idsInDefs.forEach((id) => {
			  const scopedId = `${scopeId}-${id}`;
			  defsContent = defsContent.replace(new RegExp(`(id="|url\\(#)${id}(["\\)])`, 'g'), `$1${scopedId}$2`);
			});
			if (defsContent) {
			  symbolContent += `<defs>${defsContent}</defs>`;
			}
		  }
	  
		  // Process the main content: remove unwanted tags (<defs>, <style>, <title>, <desc>, comments)
		  let mainContent = svgContentMatch[1]
			.replace(/<!--[\s\S]*?-->/g, '')
			.replace(/<title>[\s\S]*?<\/title>/g, '')
			.replace(/<desc>[\s\S]*?<\/desc>/g, '')
			.replace(/<defs[\s\S]*?<\/defs>/g, '')
			.replace(/<style[\s\S]*?<\/style>/g, '')
			.trim();
	  
		  // Replace all class="..." attributes by inlining the corresponding styles.
		  // This regex finds any tag with a class attribute.
		  mainContent = mainContent.replace(
			/(<\w+[^>]*?)\s+class="([^"]+)"([^>]*>)/g,
			(match, startTag, classNames, endTag) => {
			  const classes = classNames.trim().split(/\s+/);
			  let inlineStyleFromClasses = '';
			  classes.forEach((cls) => {
				if (cssRules[cls]) {
				  inlineStyleFromClasses += cssRules[cls] + ' ';
				}
			  });
			  inlineStyleFromClasses = inlineStyleFromClasses.trim();
	  
			  // Check if there is already an inline style in the tag.
			  let combinedTag = startTag;
			  const styleAttrMatch = combinedTag.match(/style="([^"]*)"/);
			  if (styleAttrMatch) {
				const existing = styleAttrMatch[1].trim();
				const combined = (existing + ' ' + inlineStyleFromClasses).trim();
				combinedTag = combinedTag.replace(/style="[^"]*"/, `style="${combined}"`);
			  } else if (inlineStyleFromClasses) {
				combinedTag += ` style="${inlineStyleFromClasses}"`;
			  }
			  // Append the rest of the tag, but do not include the original class attribute.
			  return combinedTag + endTag;
			}
		  );
	  
		  // Update url() references in the main content to include the scopeId.
		  mainContent = mainContent.replace(/url\(#([^)]+)\)/g, `url(#${scopeId}-$1)`);
	  
		  symbolContent += mainContent + '</symbol>';
		  spriteContent += symbolContent;
		}
	  
		spriteContent += '</svg>';
		return spriteContent;
	  }
	  
	  
	// Function to recursively get all SVG files from a directory
	async function getAllSvgFiles(dir: string, baseDir?: string): Promise<{ path: string; name: string }[]> {
		const currentBaseDir = baseDir || dir; // Use baseDir for relative path calculation if provided
		const entries = await fs.promises.readdir(dir, { withFileTypes: true });
		const files = await Promise.all(
			entries.map(async (entry) => {
				const res = path.resolve(dir, entry.name);
				if (entry.isDirectory()) {
					return await getAllSvgFiles(res, currentBaseDir);
				} else if (entry.name.endsWith('.svg')) {
					// Get relative path from base directory for the ID
					const relativePath = path.relative(currentBaseDir, res);
					// Convert path separators to forward slashes and remove .svg
					const symbolId = relativePath.replace(/\\/g, '/').replace('.svg', '');
					return [
						{
							path: res,
							name: symbolId
						}
					];
				}
				return [];
			})
		);
		return files.flat();
	}

	// Function to generate sprites
	async function generateSprites(baseIconDir: string, outputPath: string, server?: any) {
		try {
			console.log('Generating sprites...');

			// Get all SVG files, passing baseIconDir as both current and base directory
			const svgFiles = await getAllSvgFiles(baseIconDir, baseIconDir);
			console.log(`Found ${svgFiles.length} SVG files to process`);

			// Generate sprite content
			const spriteContent = await generateSpriteContent(svgFiles);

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

	let preservedSpriteContent: Buffer | null = null;

	return {
		name: 'vite-plugin-svg-sprite',
		enforce: 'post',

		async buildStart() {
			const assetsDir = path.resolve(process.cwd(), cloudflareMode ? '.svelte-kit/cloudflare/assets' : 'build/assets');
			const spritePath = path.resolve(assetsDir, `sprites-${ICONSSPRITESVERSION}.svg`);
			const devSpritePath = path.resolve(process.cwd(), 'src/assets/sprites.svg');
			const devVersionedPath = path.resolve(process.cwd(), 'static/assets', `sprites-${ICONSSPRITESVERSION}.svg`);

			if (!production) {
				const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');
				console.log('Generating initial sprites on dev server start...');
				await generateSprites(baseIconDir, devSpritePath);

				// Also copy to versioned path for production-like testing
				await fs.promises.mkdir(path.dirname(devVersionedPath), { recursive: true });
				await fs.promises.copyFile(devSpritePath, devVersionedPath);
			}
		},

		configureServer(server) {
			if (production) return;

			const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');
			const outputPath = path.resolve(process.cwd(), 'src/assets/sprites.svg');
			const devVersionedPath = path.resolve(process.cwd(), 'static/assets', `sprites-${ICONSSPRITESVERSION}.svg`);

			// Generate sprites once on server start
			generateSprites(baseIconDir, outputPath).then(() => {
				// Copy to versioned path for production-like testing
				fs.promises
					.mkdir(path.dirname(devVersionedPath), { recursive: true })
					.then(() => fs.promises.copyFile(outputPath, devVersionedPath))
					.catch(console.error);
			});
		},

		async closeBundle() {
			if (!production) return;

			const assetsDir = path.resolve(process.cwd(), cloudflareMode ? '.svelte-kit/cloudflare/assets' : 'build/assets');
			const spritePath = path.resolve(assetsDir, `sprites-${ICONSSPRITESVERSION}.svg`);
			const devSpritePath = path.resolve(process.cwd(), 'src/assets/sprites.svg');
			const devVersionedPath = path.resolve(process.cwd(), 'static/assets', `sprites-${ICONSSPRITESVERSION}.svg`);

			if (rebuildAdditionals) {
				try {
					// First delete old sprite files
					if (fs.existsSync(assetsDir)) {
						const files = await fs.promises.readdir(assetsDir);
						for (const file of files) {
							if (file.startsWith('sprites-') && file !== `sprites-${ICONSSPRITESVERSION}.svg`) {
								await fs.promises.unlink(path.join(assetsDir, file));
							}
						}
					}

					// Ensure output directories exist
					await fs.promises.mkdir(assetsDir, { recursive: true });
					await fs.promises.mkdir(path.dirname(devVersionedPath), { recursive: true });

					const baseIconDir = path.resolve(process.cwd(), 'src/assets/content/icons/icons');

					// Generate sprites
					await generateSprites(baseIconDir, spritePath);

					// Copy to all necessary locations
					await fs.promises.copyFile(spritePath, devSpritePath);
					await fs.promises.copyFile(spritePath, devVersionedPath);
				} catch (err) {
					console.error('Error generating sprite file:', err);
					throw err;
				}
			} else if (preservedSpriteContent) {
				// Restore preserved sprite file after build
				try {
					// Ensure directories exist
					await fs.promises.mkdir(assetsDir, { recursive: true });
					await fs.promises.mkdir(path.dirname(devVersionedPath), { recursive: true });

					// Write to all necessary locations
					await fs.promises.writeFile(spritePath, preservedSpriteContent);
					await fs.promises.writeFile(devSpritePath, preservedSpriteContent);
					await fs.promises.writeFile(devVersionedPath, preservedSpriteContent);
					console.log('Successfully restored preserved sprite file to all locations');

					preservedSpriteContent = null; // Clear the preserved content
				} catch (err) {
					console.error('Error restoring sprite file:', err);
					throw err;
				}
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
		fs: {
			strict: true
		},
		watch: {
			ignored: ['**/static/**', '**/src/assets/**']
		}
	},
	optimizeDeps: {
		include: ['nouislider/dist/nouislider.min.mjs']
	},
	esbuild: {
		drop: production ? ['debugger', 'console'] : []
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
		production && cloudflareMode
			? sentryVitePlugin({
				org: 'minting-dome',
				project: 'javascript-svelte'
			})
			: null
	],
	ssr: {
		noExternal: ['imask', 'svelte-qrcode']
	},
	define: {
		'process.env.NODE_ENV': JSON.stringify('development'),
		'process.env.DEVICE': JSON.stringify('desktop'),
		'process.env.PRODUCTION': production,
		'process.env.SERVERMODE': serverMode,
		'process.env.__AppVersion__': JSON.stringify(appVersionND),
		'process.env.__AppVersionView__': JSON.stringify(appVersion),
		'process.env.__ICONSVERSION__': ICONSSPRITESVERSION,
		'process.env.DOMAINS': JSON.stringify(domains)
	}
});
