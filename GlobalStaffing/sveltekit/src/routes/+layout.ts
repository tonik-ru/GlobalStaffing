import type { LayoutLoad } from './$types';
import { handleInit } from '../main-shared';
// import { readColorScheme } from '../components/Settings/Personal/Appearance.svelte';
import { readColorScheme } from '../components/Settings/Personal/readColorScheme';
import Theme from '../services/misc/themes';
import { themeID, themeData } from '../services/utilities/stores';
import { updateStatusBarColor } from '../services/misc/statusBarColor.js';
import { browserSupportClasses } from '../services/utilities/browsersupport';

import '../css/bootstrap.css';
import '../css/webapp.css';
import '../css/bootstrap_low.css';
import '../css/webapp_low.css';

export const ssr = false;
export const prerender = false;

const htmlTag = typeof document !== 'undefined' ? document.documentElement : undefined;

export const load = (async ({ params }) => {
	await handleInit();
	await readColorScheme();
	if (htmlTag) {
		htmlTag.classList.add(...browserSupportClasses());
	}

	let webName = 'BBA Technology';
	let tID = 1;
	const unsubscribe = themeID.subscribe((value) => {
		tID = value;
	});
	// tID = $themeID;
	const themeSettings: Theme = new Theme(tID);
	webName = themeSettings.themeName;
	themeData.update((value) => {
		value.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
		value.defaults.statusBarColor = themeSettings.statusBarColor;
		return value;
	});
	// $themeData.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
	// $themeData.defaults.statusBarColor = themeSettings.statusBarColor;
	updateStatusBarColor();
	// await new Promise((resolve) => setTimeout(resolve, 1000));
	return {
		wide: false,
		pageName: webName
	};
}) satisfies LayoutLoad;
