import adapterStatic from '@sveltejs/adapter-static';
import adapter from '@sveltejs/adapter-cloudflare';
import { vitePreprocess } from '@sveltejs/vite-plugin-svelte';

const cloudflareMode = typeof process.env.CF_PAGES !== 'undefined' || typeof process.env.GITHUB_ENV !== 'undefined' ? true : false;

const adapterSetting = cloudflareMode
	? adapter({
			routes: {
				include: ['/*'],
				exclude: ['/_app/*', '/assets/*', '/ContentTheme/*']
			}
		})
	: adapterStatic({
			fallback: 'index.html', // SET TO INDEX.HTML for SW old cache reasons, add default document type index.html in IIS to run locally!
			pages: 'build',
			assets: 'build'
		});

/** @type {import('@sveltejs/kit').Config} */
const config = {
	// Consult https://kit.svelte.dev/docs/integrations#preprocessors
	// for more information about preprocessors
	preprocess: vitePreprocess(),
	// preprocess: sveltePreprocess({
	// 	sourceMap: true
	// }),
	kit: {
		adapter: adapterSetting,
		prerender: { entries: [] },
		alias: {
			$components: 'src/lib/components',
			$services: 'src/lib/services',
			$elements: 'src/lib/components/elements'
		}
	},
	vitePlugin: {
		hot: {
			preserveLocalState: true
		}
	},
	onwarn: (warning, handler) => {
		const { code, frame } = warning;
		if (
			code === 'css-unused-selector' ||
			code === 'a11y-click-events-have-key-events' ||
			code.startsWith('unused-export') ||
			code.startsWith('css') ||
			code.startsWith('style') ||
			code.startsWith('a11y-no-') ||
			code.startsWith('a11y-') ||
			code.indexOf('unchanged to be resolved at runtime') > -1
		)
			return;
		console.log('onwarn', code, frame);
		handler(warning);
	}
};

export default config;
