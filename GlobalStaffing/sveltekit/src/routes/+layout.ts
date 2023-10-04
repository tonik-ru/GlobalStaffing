import type { LayoutLoad } from './$types';
import { handleInit } from '$lib/main-shared';
// import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme'; // yangqs
import Theme from '$lib/services/misc/themes';
import { themeID, themeData, accountsIncludingSub, route, storeUpdate, accountInformation, domains } from '$lib/services/utilities/stores';
import { updateStatusBarColor } from '$lib/services/misc/statusBarColor.js';
import { browserSupportClasses } from '$lib/services/utilities/browsersupport';
import { get } from 'svelte/store';
import '$lib/css/bootstrap.css';
import '$lib/css/webapp.css';
import '$lib/css/webapp-desktop-tablet.css';
import '$lib/css/webapp-desktop.css';
import '$lib/css/webapp-mobile-tablet.css';
import '$lib/css/webapp-mobile.css';
import '$lib/css/webapp-tablet.css';
import '$lib/css/bootstrap_low.css';
import '$lib/css/webapp_low.css';
import { getAccounts } from '$lib/components/Dashboard/services';
import { permissions } from '$lib/services/utilities/permissions';
import { isProduction } from '$lib/services/utilities/general';
import Storage from '$lib/services/utilities/storage';
import { version } from '$app/environment';
import { getAllParams, gotoAdvanced } from '$lib/services/utilities/urls';
import { page } from '$app/stores';
import * as Sentry from '@sentry/svelte';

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

const redirects = () => {
	const locationHost = location.host;
	// PREVENT API. DOMAINS
	//if (locationHost.startsWith('api.')) {
	//	gotoAdvanced('/404');
	//}

	// REDIRECT TO WWW. IF NOT ALREADY
	//const dots = locationHost.split('.');
	//if (dots.length < 3 && dots[0] !== 'www') {
	//	const newURL = 'https://www.' + location.host + location.pathname;
	//	window.location.href = newURL;
	//}
};

const initSentry = () => {
	const hostname = window.location.hostname;
	const _domains = get(domains);
	if (isProduction && hostname != 'localhost' && hostname.indexOf('globaltest') < 0 && Sentry) {
		const _accountInformation = get(accountInformation);
		const _themeID = get(themeID);
		const matchedTheme = _domains.find((i) => i.id === _themeID) ?? { id: 2, name: '', domain: '', api: '' };
		const _themeName = matchedTheme.name ?? '';
		const _themeDomain = matchedTheme.domain ?? '';

		Sentry.init({
			dsn: 'https://ac5afaa9a46747ba85ccff6011dba6f0@sentry.wphcube.com/18',
			release: process.env.npm_package_version,
			integrations: [
				new Sentry.BrowserTracing({
					// Set `tracePropagationTargets` to control for which URLs distributed tracing should be enabled
					tracePropagationTargets: [/^https:\/\/api\/Site/]
				}),
				new Sentry.Replay()
			],
			tracesSampleRate: 1.0,
			replaysSessionSampleRate: 0.1,
			replaysOnErrorSampleRate: 1.0
		});

		if (_accountInformation && _accountInformation.uid) {
			Sentry.setTag('theme', _themeName);
			Sentry.setTag('domain', _themeDomain);
			Sentry.setTag('uid', _accountInformation.uid);
			Sentry.setTag('uname', _accountInformation.firstName);
			Sentry.setTag('cid', _accountInformation.cid);
			Sentry.setTag('cname', _accountInformation.customerName);
		}
	}
};

type mobileView = 'page' | 'modal';

export const load = async ({ params }) => {
	const _domains = typeof process.env.DOMAINS === 'object' ? process.env.DOMAINS : ([] as tDomains);
	domains.set(_domains);

	storage.setCookie('appV', version);
	const _route = get(route);
	_route.isPublic = false;
	route.set(_route);

	if (isProduction) {
		redirects();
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

	// const contentContainer = document.querySelector('bba-content') as HTMLElement;

	// if (contentContainer) {
	// 	let startY;

	// 	// Track the starting position when touch starts
	// 	contentContainer.addEventListener(
	// 		'touchstart',
	// 		function (e) {
	// 			startY = e.touches[0].clientY;
	// 		},
	// 		{ passive: true }
	// 	);

	// 	// Handle touchmove on the content container
	// 	contentContainer.addEventListener(
	// 		'touchmove',
	// 		function (e) {
	// 			const currentY = e.touches[0].clientY;
	// 			const deltaY = startY - currentY;
	// 			const { scrollTop, scrollHeight, offsetHeight } = contentContainer;

	// 			// At the top and trying to scroll up
	// 			if (scrollTop === 0 && deltaY < 0) {
	// 				e.preventDefault();
	// 				return;
	// 			}

	// 			// At the bottom and trying to scroll down
	// 			if (Math.round(scrollHeight - scrollTop) <= offsetHeight && deltaY > 0) {
	// 				e.preventDefault();
	// 				return;
	// 			}

	// 			// Otherwise, allow scrolling
	// 			e.stopPropagation();
	// 		},
	// 		{ passive: false }
	// 	);

	// 	// Add touchmove listener to the body to prevent all scrolls
	// 	document.body.addEventListener(
	// 		'touchmove',
	// 		(e) => {
	// 			e.preventDefault();
	// 		},
	// 		{ passive: false }
	// 	);
	// }

	// let webName = 'BBA Technology';
	const tID = get(themeID);
	// tID = $themeID;
	// const domains = JSON.parse(process.env.DOMAINS ?? '') as tDomains;
	const themeSettings: Theme = new Theme(tID);
	const _themeID = get(themeID);
	const matchedTheme = _domains.find((i) => i.id === _themeID) ?? { id: 2, name: '', domain: '', api: '' };
	const _themeName = matchedTheme.name ?? '';
	const _themeDomain = matchedTheme.domain ?? '';
	const _themeAPI = matchedTheme.api ?? '';
	// webName = themeSettings.themeName;
	themeData.update((value) => {
		value.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
		value.defaults.statusBarColor = themeSettings.statusBarColor;
		value.domain.domain = _themeDomain;
		value.domain.name = _themeName;
		value.domain.id = _themeID;
		value.domain.api = _themeAPI;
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
