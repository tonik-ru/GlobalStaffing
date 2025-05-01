import { get } from 'svelte/store';
import Storage from '$lib/services/utilities/storage';
import { ColorScheme, prefersColorScheme } from '$lib/services/misc/window-stores/appearance';
import { themeData, storeUpdate } from '$lib/services/utilities/stores';
import { updateStatusBarColor } from '$lib/services/misc/statusBarColor';
import { device } from '$lib/services/utilities/general';

const _Storage = new Storage();
const html = typeof document !== 'undefined' ? document.getElementsByTagName('html')[0] : undefined;

export const readColorScheme = async () => {
	let mode = _Storage.getCookie('dark');
	if ((mode !== 'dark' && mode !== 'light') || mode === 'system') {
		mode = get(prefersColorScheme) === ColorScheme.Dark ? 'dark' : 'light';
	}
	if (html) {
		html.setAttribute('data-theme', mode);
	}
	await storeUpdate(themeData, [{ darkMode: mode === 'dark' ? true : false }]);
	await storeUpdate(device, [{ darkMode: mode === 'dark' ? true : false }], { replace: false });
	updateStatusBarColor();
	return mode;
};
