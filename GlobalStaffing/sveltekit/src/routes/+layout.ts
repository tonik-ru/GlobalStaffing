import type { LayoutLoad } from './$types';
import { getSessionSettings, handleInit } from '$lib/main-shared';
import { writable } from 'svelte/store';
// import { readColorScheme } from '$lib/components/Settings/Personal/readColorScheme'; // yangqs
import Theme from '$lib/services/misc/themes';
import { themeID, themeData, accountsIncludingSub, route, storeUpdate, accountInformation, domains, updateAccountInformation } from '$lib/services/utilities/stores';
import { updateStatusBarColor } from '$lib/services/misc/statusBarColor.js';
import { browserSupportClasses } from '$lib/services/utilities/browsersupport';
import { get } from 'svelte/store';
// import '$lib/css/bootstrap.css';
// import '$lib/css/webapp.css';
// import '$lib/css/webapp-desktop-tablet.css';
// import '$lib/css/webapp-desktop.css';
// import '$lib/css/webapp-mobile-tablet.css';
// import '$lib/css/webapp-mobile.css';
// import '$lib/css/webapp-tablet.css';
// import '$lib/css/bootstrap_low.css';
// import '$lib/css/webapp_low.css';
// import '../app.css';
import '../app.css';
import '$lib/css/all.css';
import { getAccounts } from '$lib/components/Dashboard/services';
import { permissions } from '$lib/services/utilities/permissions';
import { isProduction } from '$lib/services/utilities/general';
import Storage from '$lib/services/utilities/storage';
import { version } from '$app/environment';
import { getAllParams } from '$lib/services/utilities/urls';
import { goto } from '$app/navigation';
import { initViewportHeight } from '$lib/services/misc/window-stores/viewport-height';

export const ssr = false;
export const prerender = false;

const updateRouteParams = async (params?, store = true) => {
	let p = getAllParams(true, params ? params : undefined);
	if (store) {
		await storeUpdate(route, { params: p }, { replace: false });
	}
	return p;
};

const storage = new Storage();

const htmlTag = typeof document !== 'undefined' ? document.documentElement : undefined;
let _permissions = get(permissions);

type mobileView = 'page' | 'modal';

let prevUrl: URL;
let initialized = writable(0);

export const load = (async ({ url, parent, route: routeStore }) => {
	const r = await handleRedirect({ url });
	if (r !== undefined) {
		return;
	}
	await parent();
	storage.setCookie('appV', version, 60 * 60 * 24);
	const _route = get(route);
	const isPublic = routeStore?.id?.includes('/(public)') ?? false;
	_route.params = await updateRouteParams(location.search, false);
	_route.isPublic = isPublic;
	route.set(_route);
	if (!prevUrl || (prevUrl && prevUrl.pathname !== url.pathname)) {
		const _initialized = get(initialized);
		if (_initialized <= 0) {
			await handleInit({ url });
			initialized.set(_initialized + 1);
		} else {
			// await getSessionSettings();
		}
		initialized.set(_initialized + 1);
	}
	_permissions = get(permissions);
	prevUrl = url;
	if (_permissions.isLoggedIn) {
		let _accountsIncludingSub = get(accountsIncludingSub);
		if (!_accountsIncludingSub.length) {
			await getAccounts({ includeBalance: false, cache: true, forceNewCache: true, returnIncludingSubAccounts: true });
		}
		_accountsIncludingSub = get(accountsIncludingSub);
	} else {
		if (!url.pathname.toLowerCase().startsWith('/login') && !url.pathname.toLowerCase().startsWith('/register') && !isPublic) {
			console.log('gotoLogin layout.ts 73');
			return goto('/login');
		}
	}
	if (htmlTag) {
		htmlTag.classList.add(...browserSupportClasses());
	}
	await updateRouteParams(location.search);
	initViewportHeight();
	return {
		wide: false,
		permissions: _permissions,
		title: '',
		mobileView: 'page' as mobileView,
		autoScale: true,
		allowScroll: true,
		contentPadding: url.pathname === '/' ? 6 : 6,
		contentPaddingMobile: url.pathname === '/' ? 0 : 5,
		slug: '',
		tabs: [] as UI.tabs[]
	};
}) satisfies LayoutLoad;

const handleRedirect = async ({ url }) => {
	if (url.pathname.toLowerCase() === '/backoffice/mining') {
		return await goto('/mining/dashboard');
	} else if (url.pathname.toLowerCase() === '/backoffice/mining/assets') {
		return await goto('/mining/assets');
	}
};
