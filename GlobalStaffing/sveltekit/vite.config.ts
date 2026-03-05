import { sentryVitePlugin } from '@sentry/vite-plugin';
import { sveltekit } from '@sveltejs/kit/vite';
import { defineConfig } from 'vitest/config';
import { viteCommonjs } from '@originjs/vite-plugin-commonjs';
import dns from 'dns';
import fs from 'fs';
import path from 'path';
import { viteStaticCopy } from 'vite-plugin-static-copy';
import { themeBuildProcess } from './src/lib/services/misc/themes';
import domains from './domains.json';
import util from 'util';
import type { Plugin } from 'vite';
import { optimize } from 'svgo';
import crypto from 'crypto';
import tailwindcss from '@tailwindcss/vite';

dns.setDefaultResultOrder('verbatim');

function cspConnectSrcFromDomains(domainsList: { domain?: string; api?: string; cf?: string }[]): string {
	const connectSrcHosts = new Set<string>();
	for (const entry of domainsList) {
		if ((entry.cf ?? '').toLowerCase() === 'local') continue;
		for (const urlStr of [entry.domain, entry.api]) {
			if (!urlStr || !urlStr.startsWith('https://')) continue;
			try {
				const u = new URL(urlStr);
				const host = u.hostname.toLowerCase();
				if (host === 'localhost' || host.endsWith('.localhost')) continue;
				connectSrcHosts.add(`https://${host}`);
				const parts = host.split('.');
				if (parts.length >= 2) {
					const base = parts.slice(-2).join('.');
					connectSrcHosts.add(`https://*.${base}`);
				}
			} catch {
				// skip invalid URLs
			}
		}
	}
	return [...connectSrcHosts].sort().join(' ');
}

function generateHeadersPlugin(): Plugin {
	return {
		name: 'generate-headers-from-domains',
		buildStart() {
			const templatePath = path.join(process.cwd(), 'static', '_headers.template');
			const outPath = path.join(process.cwd(), 'static', '_headers');
			if (!fs.existsSync(templatePath)) return;
			const template = fs.readFileSync(templatePath, 'utf8');
			if (!template.includes('{{CSP_CONNECT_SRC}}')) {
				throw new Error('static/_headers.template is missing {{CSP_CONNECT_SRC}} placeholder');
			}
			const cspDomains = cspConnectSrcFromDomains(domains);
			const content = template.replaceAll('{{CSP_CONNECT_SRC}}', cspDomains);
			if (content.includes('{{CSP_CONNECT_SRC}}')) {
				throw new Error('Failed to replace {{CSP_CONNECT_SRC}} in static/_headers.template');
			}
			fs.writeFileSync(outPath, content, 'utf8');
		}
	};
}

async function calculateIconsHash(): Promise<string> {
	const iconsDir = path.join(process.cwd(), 'src', 'assets', 'content', 'icons', 'icons');
	const hash = crypto.createHash('md5');

	async function processDirectory(dir: string) {
		const entries = await fs.promises.readdir(dir, { withFileTypes: true });
		for (const entry of entries.sort((a, b) => a.name.localeCompare(b.name))) {
			// Sort for consistency
			const fullPath = path.join(dir, entry.name);
			if (entry.isDirectory()) {
				await processDirectory(fullPath);
			} else if (entry.isFile() && entry.name.endsWith('.svg')) {
				// Add the relative path to the hash
				const relativePath = path.relative(iconsDir, fullPath);
				hash.update(relativePath); // Include the file path in hash
				const content = await fs.promises.readFile(fullPath);
				hash.update(content);
			}
		}
	}

	await processDirectory(iconsDir);
	return hash.digest('hex').substring(0, 8); // Use first 8 characters of hash
}

const ICONSSPRITESVERSION = await calculateIconsHash();
const appVersion = process.env.npm_package_version;
const appVersionND = appVersion !== undefined ? appVersion.replaceAll('.', '') : '';
let production = process.env.NODE_ENV === 'production';
let development = process.env.NODE_ENV === 'development';
const cloudflareMode = typeof process.env.CF_PAGES !== 'undefined' || typeof process.env.GITHUB_ENV !== 'undefined';
let serverMode = false;
let branchName = production && process.env.GITHUB_REF_NAME ? process.env.GITHUB_REF_NAME : '';
let stagingMode = production ? (branchName.includes('production') ? false : true) : false;
let spritesGenerated = false;

console.log('stagingMode', stagingMode);

const buildPath = cloudflareMode ? './.svelte-kit/cloudflare/assets' : './build/assets';
const assets = cloudflareMode ? '/assets' : '/assets';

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

function excludeFilesInBuild(): Plugin {
	return {
		name: 'exclude-seed-files',
		resolveId(source) {
			if (production && source.includes('__seed')) {
				return { id: source, external: true, moduleSideEffects: false };
			}
			return null;
		},
		load(id) {
			if (production && id.includes('__seed')) {
				return 'export default {};';
			}
			return null;
		},
		transform(code, id) {
			if (!production) return null;

			if (code.includes('__seed')) {
				let transformedCode = code;

				const importRegex = /import\s+\{([^}]+)\}\s+from\s+['"]([^'"]*__seed[^'"]*)['"]\s*;?/g;
				const matches = [...code.matchAll(importRegex)];

				for (const match of matches) {
					const importedNames = match[1].split(',').map((name) => name.trim());
					transformedCode = transformedCode.replace(match[0], '');

					for (const name of importedNames) {
						const constDeclaration = `const ${name} = {};`;
						transformedCode = constDeclaration + '\n' + transformedCode;
					}
				}

				const defaultImportRegex = /import\s+(\w+)\s+from\s+['"]([^'"]*__seed[^'"]*)['"]\s*;?/g;
				const defaultMatches = [...code.matchAll(defaultImportRegex)];

				for (const match of defaultMatches) {
					const importName = match[1];
					transformedCode = transformedCode.replace(match[0], `const ${importName} = {};`);
				}

				return { code: transformedCode, map: null };
			}

			return null;
		}
	};
}

process.argv.forEach((val) => {
	if (val === 'server') {
		serverMode = true;
		production = true;
	}
});

const viteStaticCopyTargets: any[] = [
	{ preserveTimestamps: true, src: './src/web.config', dest: './' },
	{ preserveTimestamps: true, src: 'src/assets/content/flags', dest: './assets/content/' },
	{ preserveTimestamps: true, src: 'src/assets/content/images', dest: './assets/content/' },
	{ preserveTimestamps: true, src: 'src/assets/content/icons/icons', dest: './assets/content/icons/' },
	{ preserveTimestamps: true, src: 'src/assets/content/icons/nopack', dest: './assets/content/icons/' },
	{ preserveTimestamps: true, src: 'src/assets/css', dest: './assets/' }
];
viteStaticCopyTargets.push(...themeBuildProcess(appVersionND, domains));

if (!production) {
	const iconSpritePlugin = await IconSpritePlugin();
	if (iconSpritePlugin) {
		await iconSpritePlugin.closeBundle();
	}
}

async function IconSpritePlugin() {
	try {
		async function getAllSvgFiles(dir: string): Promise<string[]> {
			try {
				const entries = await fs.promises.readdir(dir, { withFileTypes: true });
				const files = await Promise.all(
					entries.map(async (entry) => {
						const fullPath = path.resolve(dir, entry.name);
						if (entry.isDirectory()) {
							// Recursively scan subdirectories
							return getAllSvgFiles(fullPath);
						} else if (entry.isFile() && entry.name.endsWith('.svg')) {
							return [fullPath];
						}
						return [];
					})
				);
				// Flatten the array of arrays into a single array of file paths
				return files.flat();
			} catch (error) {
				console.error(`Error scanning directory ${dir}:`, error);
				return [];
			}
		}

		async function generateIconSprite() {
			const iconsDir = path.join(process.cwd(), 'src', 'assets', 'content', 'icons', 'icons');
			const files = await getAllSvgFiles(iconsDir);

			if (files.length === 0) {
				console.warn('No SVG files found in', iconsDir, 'or its subdirectories');
			}
			let symbols = '';
			const cryptoSVGs: string[] = [];
			for (const filePath of files) {
				if (filePath.includes('\\crypto\\') || filePath.includes('/crypto/')) {
					const includeType = filePath.includes('\\crypto\\') ? 0 : 1;
					let coinName =
						filePath
							?.split(includeType == 0 ? '\\' : '/')
							?.pop()
							?.split('.')
							?.shift() ?? '';
					cryptoSVGs.push(coinName);
				}
				const svgContent = await fs.promises.readFile(filePath, 'utf8');
				// Generate ID that preserves folder structure
				const relativePath = path.relative(iconsDir, filePath);
				const id = relativePath
					.replace(/\.svg$/, '') // Remove .svg extension
					.replace(/\\/g, '/') // Convert Windows backslashes to forward slashes
					.toLowerCase(); // Lowercase for consistency

				// Create a prefix-safe ID by replacing slashes with underscores
				const prefixSafeId = id.replace(/\//g, '__');

				// Optimize SVG and make IDs/classes unique using the icon ID as prefix
				const optimizedSvg = optimize(svgContent, {
					plugins: [
						{
							name: 'preset-default',
							params: {
								overrides: {
									removeViewBox: false,
									cleanupIds: false,
									mergePaths: false,
									inlineStyles: {
										onlyMatchedOnce: false
									}
								}
							}
						},
						{
							name: 'prefixIds',
							params: {
								prefix: `${prefixSafeId}-`,
								delim: '_',
								prefixClassNames: true,
								prefixIds: true
							}
						}
					],
					multipass: true
				});

				if (!optimizedSvg.data) continue;

				// Extract the content between <svg> tags
				const contentMatch = optimizedSvg.data.match(/<svg[^>]*>([\s\S]*?)<\/svg>/);
				if (!contentMatch) continue;

				const viewBoxMatch = optimizedSvg.data.match(/viewBox=["']([^"']+)["']/);
				const viewBox = viewBoxMatch ? viewBoxMatch[1] : '0 0 24 24';

				// Keep the content exactly as is, just wrapped in a symbol tag with all necessary namespaces
				symbols += `<symbol xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="${viewBox}" id="${id}">${contentMatch[1]}</symbol>`;
			}

			// Create the sprite with all necessary namespaces
			const sprite = `<?xml version="1.0" encoding="UTF-8"?>
      <svg style="display: block;" aria-hidden="true" xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink">
        ${symbols}
      </svg>`;

			// Determine the output path based on environment
			let outputPath;
			if (!production) {
				outputPath = path.join(process.cwd(), 'src', 'assets', `sprites-${ICONSSPRITESVERSION}.svg`);
			} else if (cloudflareMode) {
				outputPath = path.join(process.cwd(), buildPath, `sprites-${ICONSSPRITESVERSION}.svg`);
			} else {
				outputPath = path.join(process.cwd(), 'build', 'assets', `sprites-${ICONSSPRITESVERSION}.svg`);
			}

			// Ensure the output directory exists first
			await fs.promises.mkdir(path.dirname(outputPath), { recursive: true });

			// Clean up old sprite files
			try {
				const outputDir = path.dirname(outputPath);
				const existingFiles = await fs.promises.readdir(outputDir);
				for (const file of existingFiles) {
					if (file.startsWith('sprites-') && file.endsWith('.svg')) {
						await fs.promises.unlink(path.join(outputDir, file));
					}
				}
				console.log('cryptoSVGs', cryptoSVGs);
				// store cryptoSVGs as coins.txt in the output directory
				await fs.promises.writeFile(path.join(outputDir, `coins-${ICONSSPRITESVERSION}.js`), `export const coins = ${JSON.stringify(cryptoSVGs)};`, 'utf8');
			} catch (error) {
				// Directory might not exist yet, which is fine
				console.log('No previous sprite files to clean up');
			}

			await fs.promises.writeFile(outputPath, sprite, 'utf8');
		}

		return {
			name: 'icon-sprite-plugin',
			closeBundle() {
				return generateIconSprite();
			}
		};
	} catch (error) {
		console.error('Error generating icon sprite:', error);
	}
}

function LucideAutoImportPlugin(): Plugin {
	const VIRTUAL_ID = 'virtual:lucide-icons';
	const RESOLVED_ID = '\0' + VIRTUAL_ID;
	const lucideNames = new Set<string>();
	let server: any;

	function scanForLucideIcons(code: string) {
		const regex = /["'`]lucide\/([\w-]+)["'`]/g;
		let match;
		const found = new Set<string>();
		while ((match = regex.exec(code)) !== null) {
			found.add(match[1]);
		}
		return found;
	}

	function generateModule() {
		if (lucideNames.size === 0) return 'export default {};';
		const lines: string[] = [];
		const entries: string[] = [];
		for (const name of [...lucideNames].sort()) {
			const varName = 'icon_' + name.replace(/-/g, '_');
			lines.push(`import ${varName} from 'lucide/dist/esm/icons/${name}';`);
			entries.push(`  '${name}': ${varName}`);
		}
		lines.push(`export default {\n${entries.join(',\n')}\n};`);
		return lines.join('\n');
	}

	return {
		name: 'vite-plugin-lucide-auto',
		enforce: 'pre',

		configureServer(s: any) {
			server = s;
		},

		async buildStart() {
			const srcDir = path.join(process.cwd(), 'src');
			async function scanDir(dir: string) {
				const entries = await fs.promises.readdir(dir, { withFileTypes: true });
				for (const entry of entries) {
					const fullPath = path.join(dir, entry.name);
					if (entry.isDirectory()) {
						await scanDir(fullPath);
					} else if (entry.isFile() && entry.name.endsWith('.svelte')) {
						const content = await fs.promises.readFile(fullPath, 'utf-8');
						for (const name of scanForLucideIcons(content)) {
							lucideNames.add(name);
						}
					}
				}
			}
			await scanDir(srcDir);
			if (lucideNames.size > 0) {
				console.log(`[lucide] Auto-detected ${lucideNames.size} icon(s): ${[...lucideNames].sort().join(', ')}`);
			}
		},

		resolveId(id: string) {
			if (id === VIRTUAL_ID) return RESOLVED_ID;
		},

		load(id: string) {
			if (id === RESOLVED_ID) return generateModule();
		},

		handleHotUpdate({ file, read }: any) {
			if (file.endsWith('.svelte')) {
				return read().then((code: string) => {
					const newNames = scanForLucideIcons(code);
					let changed = false;
					for (const name of newNames) {
						if (!lucideNames.has(name)) {
							lucideNames.add(name);
							changed = true;
							console.log(`[lucide] Auto-added icon: ${name}`);
						}
					}
					if (changed && server) {
						const mod = server.moduleGraph.getModuleById(RESOLVED_ID);
						if (mod) {
							server.moduleGraph.invalidateModule(mod);
							return [mod];
						}
					}
				});
			}
		}
	};
}

export default defineConfig({
	clearScreen: false,
	server: {
		hmr: true,
		// host: '192.168.185.14',
		port: 5555,
		fs: { strict: true },
		watch: {
			ignored: ['**/static/**']
		}
	},
	optimizeDeps: {
		include: ['nouislider/dist/nouislider.min.mjs']
	},
	esbuild: {
		drop: production && !stagingMode ? ['debugger', 'console'] : []
		// drop: production ? ['debugger'] : []
	},
	build: {
		emptyOutDir: true,
		chunkSizeWarningLimit: 1000,
		sourcemap: 'hidden',
		minify: 'esbuild',
		target: 'es2020'
	},
	plugins: [
		generateHeadersPlugin(),
		LucideAutoImportPlugin(),
		deleteViteConfigBackups(),
		excludeFilesInBuild(),
		sveltekit(),
		tailwindcss(),
		viteCommonjs(),
		viteStaticCopy({ targets: viteStaticCopyTargets }),
		production
			? {
					name: 'postbuild-commands',
					closeBundle: async () => {
						if (spritesGenerated) return;
						spritesGenerated = true;
						const iconSpritePlugin = await IconSpritePlugin();
						if (iconSpritePlugin) {
							await iconSpritePlugin.closeBundle();
						}
					}
				}
			: null,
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
		'process.env.DEVELOPMENT': development,
		'process.env.SERVERMODE': serverMode,
		'process.env.__AppVersion__': JSON.stringify(appVersionND),
		'process.env.__AppVersionView__': JSON.stringify(appVersion),
		'process.env.__ICONSVERSION__': JSON.stringify(ICONSSPRITESVERSION),
		'process.env.DOMAINS': JSON.stringify(domains),
		'process.env.STAGING': JSON.stringify(stagingMode)
	}
});
