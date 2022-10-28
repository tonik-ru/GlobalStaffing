import { get } from 'svelte/store';
import { route, themeData, storeUpdate } from '../utilities/stores';

export const updateStatusBarColor = () => {
	const _route = get(route);
	const _themeData = get(themeData);
	if (_route.isDashboard) {
		if (_route.modalComponent.fullscreenModals) {
			_themeData.statusBarColor = _themeData.defaults.statusBarColor;
		} else {
			_themeData.statusBarColor = _themeData.defaults.bgPanelsColor;
		}
	} else {
		_themeData.statusBarColor = _themeData.defaults.statusBarColor;
	}
	return storeUpdate(themeData, _themeData);
};
