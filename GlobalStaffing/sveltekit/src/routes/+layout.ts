import type { LayoutLoad } from './$types';
import { handleInit } from '$lib/main-shared';
// import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme'; // yangqs
import Theme from '$lib/services/misc/themes';
import { themeID, themeData, accountsIncludingSub, route, storeUpdate } from '$lib/services/utilities/stores';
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
import { getAllParams } from '$lib/services/utilities/urls';
import { page } from '$app/stores';
import * as Sentry from '@sentry/browser';
import { Integrations } from '@sentry/tracing';

export const ssr = false;
export const prerender = false;

const updateRouteParams = async (params?) => {
	let p = getAllParams(true, params ? params : undefined);
	await storeUpdate(route, { params: p }, { replace: false });
	return p;
};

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

const initSentry = () => {
	const hostname = window.location.hostname;
	// if (isProduction && hostname != "localhost" && hostname.indexOf("globaltest") < 0 ) {
	// 		Sentry.init({
	// 			dsn: 'https://ac5afaa9a46747ba85ccff6011dba6f0@sentry.wphcube.com/18',
	// 			integrations: [new Integrations.BrowserTracing()],
	// 			tracesSampleRate: 1.0,
	// 		});
	// 		if (Sentry && $accountInformation && $accountInformation.uid) {
	// 			Sentry.setTag('uid', $accountInformation.uid);
	// 			Sentry.setTag('uname', $accountInformation.firstName);
	// 			Sentry.setTag('cid', $accountInformation.cid);
	// 			Sentry.setTag('cname', $accountInformation.customerName);
	// 		}
	// 	}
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
	// await readColorScheme(); // yangqs
	await handleInit();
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

	await updateRouteParams(location.search);

	initSentry();
	return {
		wide: false,
		title: '',
		headingAbsolutePosition: false,
		mobileView: 'page' as mobileView,
		slug: ''
	};
}; // satisfies LayoutLoad; // yangqs
