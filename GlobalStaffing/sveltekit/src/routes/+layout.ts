import type { LayoutLoad } from './$types';
import { handleInit } from '$lib/main-shared';
// import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme'; // yangqs
import Theme from '$lib/services/misc/themes';
import { themeID, themeData, accountsIncludingSub, route } from '$lib/services/utilities/stores';
import { updateStatusBarColor } from '$lib/services/misc/statusBarColor.js';
import { browserSupportClasses } from '$lib/services/utilities/browsersupport';
import { get } from 'svelte/store';
import '$lib/css/bootstrap.css';
import '$lib/css/webapp.css';
import '$lib/css/bootstrap_low.css';
import '$lib/css/webapp_low.css';
import { getAccounts } from '$lib/components/Dashboard/services';
import { permissions } from '$lib/services/utilities/permissions';
import { isProduction } from '$lib/services/utilities/general';
import Storage from '$lib/services/utilities/storage';
import { version } from '$app/environment';

export const ssr = false;
export const prerender = false;

const storage = new Storage();

const htmlTag = typeof document !== 'undefined' ? document.documentElement : undefined;
let _permissions = get(permissions);

const redirectToWWW = () => {
	const dots = location.host.split('.');
	if (dots.length < 3 && dots[0] !== 'www') {
		const newURL = 'https://www.' + location.host + location.pathname;
		window.location.href = newURL;
	}
};

type mobileView = 'page' | 'modal';

export const load = async ({ params }) => {
	storage.setCookie('appV', version);

	const _route = get(route);
	_route.isPublic = false;
	route.set(_route);

	if (isProduction) {
		redirectToWWW();
	}
	await handleInit();
	// await readColorScheme(); // yangqs
	_permissions = get(permissions);
	if (_permissions.isLoggedIn) {
		let _accountsIncludingSub = get(accountsIncludingSub);
		if (!_accountsIncludingSub.length) {
			await getAccounts({ cache: true, forceNewCache: true, returnIncludingSubAccounts: true });
		}
		_accountsIncludingSub = get(accountsIncludingSub);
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
		headingAbsolutePosition: false,
		mobileView: 'page' as mobileView,
		slug: ''
	};
}; // satisfies LayoutLoad; // yangqs
