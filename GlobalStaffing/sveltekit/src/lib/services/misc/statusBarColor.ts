import { get } from 'svelte/store';
import { route, themeData, storeUpdate } from '../utilities/stores';
import { ColorScheme, prefersColorScheme } from '$lib/services/misc/window-stores/appearance';
import Storage from '$lib/services/utilities/storage';

export const updateStatusBarColor = () => {
	const _route = get(route);
	const _themeData = get(themeData);
	const storage = new Storage();
	const defaultStatusBarColor = _themeData.darkMode ? _themeData.defaults?.statusBarColor_dark : _themeData.defaults?.statusBarColor;
	const defaultBGPanelsColor = _themeData.darkMode ? _themeData.defaults?.bgPanelsColor_dark : _themeData.defaults?.bgPanelsColor;
	if (_route.isDashboard) {
		if (_route.modalComponent.fullscreenModals && defaultStatusBarColor) {
			_themeData.statusBarColor = defaultStatusBarColor;
		} else if (defaultBGPanelsColor) {
			_themeData.statusBarColor = defaultBGPanelsColor;
		}
	} else if (defaultStatusBarColor) {
		_themeData.statusBarColor = defaultStatusBarColor;
	}

	const preferdColorScheme = get(prefersColorScheme);

	if (!_themeData.darkMode && preferdColorScheme === 1) {
		_themeData.darkMode = true;
	}
	const themeCookie = storage.getCookie('dark');
	if (themeCookie && themeCookie !== 'system') {
		_themeData.darkMode = themeCookie === 'dark' ? true : false;
	}
	return storeUpdate(themeData, _themeData);
};
