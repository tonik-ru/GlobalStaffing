// See https://kit.svelte.dev/docs/types#app
// for information about these interfaces
// and what to do when importing types

// 🔴🔴🔴 IMPORTANT BBA INTERNALIZED FORMATS:
// Prefixes for types and intefraces names logic:
// I - for interfaces created and used for front end purposes, example: IAccountNFTAssetTag
// T - for types created and used for front end purposes, example: TApps
// SERVER_ for all server objects that are sent back to the server to process, example: SERVER_IAccountNFTAttachment

// 🙏 Store general types in app.d.ts, specific types should go in appropriate Components folders /src/components/...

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
	interface Readable<T> {
		/**
		 * Subscribe on value changes.
		 * @param run subscription callback
		 * @param invalidate cleanup callback
		 */
		subscribe(this: void, run: Subscriber<T>, invalidate?: Invalidator<T>): Unsubscriber;
	}
	interface Writable<T> extends Readable<T> {
		/**
		 * Set value and inform subscribers.
		 * @param value to set
		 */
		set(this: void, value: T): void;
		/**
		 * Update value using callback and inform subscribers.
		 * @param updater callback
		 */
		update(this: void, updater: Updater<T>): void;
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
