import { writable } from 'svelte/store';
import { storeUpdate } from '$lib/services/utilities/stores';
import { simpleHash } from '$services/utilities/encryptor';
import Storage from '$services/utilities/storage';
export type tHBConfig = {
	open: boolean;
	title?: string;
	message?: string;
	sub?: string;
	type?: 'info' | 'warning' | 'error' | 'success';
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
		const cfg: tHBConfig = { ...config, open: true, timeout: config.timeout ?? 6000 };
		await storeUpdate(helloBar, { config: cfg }, { replace: true });
		if (!this.preventResetRequested) {
			await this.reset(cfg.timeout);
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

export interface ErrorModal {
	id: string | number;
	title: string;
	message: string;
	details?: string;
	trace?: string;
	errorData?: Array<iDataItem>;
	critical: boolean;
	onClose?: () => void;
	onSubmit?: () => void;
	submitText?: string;
}

export const ErrorModal = writable<ErrorModal[]>([]);
export const ErrorModalRemove = (id: string | number) => {
	ErrorModal.update((modals) => modals.filter((modal) => modal.id !== id));
};
export const ErrorModalAdd = (modal: ErrorModal) => {
	const storage = new Storage();
	const modelIDtoCryptoKey = simpleHash(modal.id.toString());
	const cookieValue = storage.getCookie(`errs_${modelIDtoCryptoKey}`);
	if (cookieValue && cookieValue === 'true') {
		return;
	}
	ErrorModal.update((modals) => {
		// prevent the same id from being added twice
		if (modals.some((m) => m.id === modal.id)) {
			return modals;
		}
		return [...modals, modal];
	});
};
