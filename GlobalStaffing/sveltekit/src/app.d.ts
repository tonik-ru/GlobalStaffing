// See https://kit.svelte.dev/docs/types#app
// for information about these interfaces
// and what to do when importing types
import { version } from './package.json';
declare global {
	namespace App {
		// interface Error {}
		// interface Locals {}
		// interface PageData {}
		// interface Platform {}
		interface Platform {
			env?: {
				NODE_VERSION: 18.14;
				APP_VERSION: version;
			};
		}
	}
}
declare module 'cupertino-pane/dist/modules';
declare module 'chartist';
declare module 'intro.js';
declare module 'litepicker/dist/plugins/mobilefriendly';
declare module 'sortablejs';
declare module 'papaparse';
declare module 'svelte-file-dropzone';
declare module 'svelte-qrcode';
declare module 'file-saver';
declare module 'vite-plugin-pwa';
declare module 'virtual:pwa-register/svelte';
