import type { LayoutLoad } from './$types';
import { handleInit } from '../main-shared';
// import { readColorScheme } from '../components/Settings/Personal/readColorScheme'; // yangqs
import Theme from '../services/misc/themes';
import { themeID, themeData, accountsIncludingSub } from '../services/utilities/stores';
import { updateStatusBarColor } from '../services/misc/statusBarColor.js';
import { browserSupportClasses } from '../services/utilities/browsersupport';
import { get } from 'svelte/store';
import '../css/bootstrap.css';
import '../css/webapp.css';
import '../css/bootstrap_low.css';
import '../css/webapp_low.css';
import { getAccounts } from '../components/Dashboard/services';
import { permissions } from '../services/utilities/permissions';
import { isProduction } from '../services/utilities/general';

export const ssr = false;
export const prerender = false;

const htmlTag = typeof document !== 'undefined' ? document.documentElement : undefined;
const _permissions = get(permissions);

const redirectToWWW = () => {
	const dots = location.host.split('.');
	if (dots.length < 3 && dots[0] !== 'www') {
		const newURL = 'https://www.' + location.host + location.pathname;
		window.location.href = newURL;
	}
};

export const load = async ({ params }) => {
	if (isProduction) {
		redirectToWWW();
	}
	await handleInit();
	// await readColorScheme(); // yangqs
	if (_permissions.isLoggedIn) {
		const _accountsIncludingSub = get(accountsIncludingSub);
		if (!_accountsIncludingSub.length) {
			await getAccounts({ cache: true, forceNewCache: true });
		}
	}

	if (htmlTag) {
		htmlTag.classList.add(...browserSupportClasses());
	}

	// let webName = 'BBA Technology';
	const tID = get(themeID);
	// tID = $themeID;
	const themeSettings: Theme = new Theme(tID);
	// webName = themeSettings.themeName;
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
		title: '',
		layoutConfig: {
			headingAbsolutePosition: false
		},
		slug: ''
	};
}; // satisfies LayoutLoad; // yangqs
