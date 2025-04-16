import { writable } from 'svelte/store';
import { storeUpdate } from '$lib/services/utilities/stores';

export type tHBConfig = {
	open: boolean;
	title?: string;
	message?: string;
	sub?: string;
	type: 'info' | 'warning' | 'error' | 'success';
	timeout?: number;
};

let hbTimer: NodeJS.Timeout;

export class HelloBar {
	config: tHBConfig = {
		open: false,
		title: '',
		message: '',
		sub: '',
		type: 'success',
		timeout: 6000
	};

	tmr: NodeJS.Timeout | undefined;
	preventResetRequested = false;

	open = async (config: tHBConfig) => {
		config.open = true;
		if (!config.timeout) config.timeout = 6000;
		await storeUpdate(helloBar, new HelloBar(), { replace: true }); // resets before new open
		await storeUpdate(helloBar, { config }, { replace: true });
		if (!this.preventResetRequested) {
			await this.reset(config.timeout);
		}
	};

	preventReset = async () => {
		clearTimeout(hbTimer);
		this.preventResetRequested = true;
	};

	reset = async (timeout: number) => {
		clearTimeout(hbTimer);
		hbTimer = setTimeout(async () => {
			console.log(timeout);
			await storeUpdate(helloBar, new HelloBar(), { replace: true });
			this.preventResetRequested = false;
		}, timeout);
	};
}
export const helloBar = writable(new HelloBar());
