/* eslint-disable @typescript-eslint/no-unused-vars */
import Data from '$lib/services/utilities/data';
import fetch from '$lib/services/utilities/fetch';
import { get } from 'svelte/store';
import { getParam, resolveDomain } from '$lib/services/utilities/urls';
import Storage from '$lib/services/utilities/storage';
import _ from '$lib/services/utilities/languages';
import { sessionSettings, escrow, storeUpdate, latestLoginStatus, pendingInvoices, updateAccountInformation, accountInformation } from '$lib/services/utilities/stores';
import { refreshToken, startSessionExpireCountdown, getToken } from '$lib/services/utilities/fetch';
import { clearSession, userLogoff } from '$lib/components/Login/services';
import { isProduction } from '$lib/services/utilities/general';
import { updatePermissions } from '$lib/services/utilities/permissions';
import { eLoginStatus } from './services/misc/types';
import { page } from '$app/stores';
import { dateConvertToUTC, dateConvertToUTCString, dateNowUTC } from '$lib/services/utilities/dates';

const storage = new Storage();
const _data = new Data();
let autoLogoff: boolean | 'expired' = false;

export const getSessionSettings = async (payload?: Partial<Session.getSessionSettingsPayload>): Promise<Session.sessionSettingsResult | undefined> => {
	try {
		const requestObj: Partial<Session.getSessionSettingsPayload> = payload ? payload : {};
		const _accountInformation = get(accountInformation);
		const request = await fetch.POSTJSONSILENT('sessionSettings', requestObj, { cache: _accountInformation.isLoggedIn ? true : false, cacheMaxAgeSeconds: 10 });
		if (request.ok) {
			const set = await request.json();
			if (typeof set != 'object' || set == undefined) return undefined; // could be 520 CF error or similar, ignore
			const locale = navigator.language ?? 'en-US';
			const decimals = new Intl.NumberFormat(locale).formatToParts(1.1).find((part) => part.type === 'decimal')?.value ?? '.';
			const thousands = new Intl.NumberFormat(locale).formatToParts(1000).find((part) => part.type === 'group')?.value ?? ',';
			set['locale'] = locale;
			set['decimals'] = decimals;
			set['thousands'] = thousands;
			await updatePermissions(set);
			if (set && set.tokenDt && !set.tokenDt.startsWith('000')) {
				const dateNow = dateNowUTC();
				let tokenDate = 0;
				const sidDt = storage.get('sidDt');
				if (sidDt && sidDt != 'undefined') {
					tokenDate = dateConvertToUTC(sidDt);
				} else {
					tokenDate = dateConvertToUTC(set.tokenDt);
				}

				autoLogoff = autoLogoff === 'expired' ? 'expired' : true;

				// SESSION EXPIRATION TIMER IF LOGGED IN
				if (set.loginStatus === eLoginStatus.Success) {
					let resultInMinutes = Math.round((tokenDate - dateNow) / 60000);
					if (resultInMinutes < 3 && resultInMinutes > 0) {
						await refreshToken();
					} else if (resultInMinutes < 0 && !location.pathname.toLowerCase().startsWith('/login') && !location.pathname.toLowerCase().startsWith('/register')) {
						tokenDate = dateConvertToUTC(set.tokenDt);
						resultInMinutes = Math.round((tokenDate - dateNow) / 60000);
						if (resultInMinutes < 0) {
							clearInterval(refreshTmr);
							startSessionUpdateStarted = false;
							userLogoff({ auto: autoLogoff });
						} else {
							await refreshToken();
						}
					}
				} else {
					clearInterval(refreshTmr);
					startSessionUpdateStarted = false;
					if (!location.pathname.toLowerCase().startsWith('/login') && !location.pathname.toLowerCase().startsWith('/register')) {
						userLogoff({ auto: autoLogoff });
					}
				}
			} else if (set && ((set.tokenDt && set.tokenDt.startsWith('000')) || !set.isLoggedIn)) {
				const sid = storage.get('sid');

				if (sid && sid != 'undefined') {
					storage.remove('sid');
					storage.deleteCookie('sid');
					clearInterval(refreshTmr);
					startSessionUpdateStarted = false;
					userLogoff({ auto: autoLogoff, allowPublic: true });
				} else {
					await getToken();
				}
			}
			if (requestObj && requestObj.escrow) {
				escrow.update((value) => (value = set.escrow));
			}
			if (set) {
				sessionSettings.update((value) => (value = set));
				await storeUpdate(latestLoginStatus, set.loginStatus);
			}
			return set;
		} else {
			return undefined;
		}
	} catch (error) {
		console.error('Failed to get session settings:', error);
		return undefined;
	}
};

let refreshTmr: NodeJS.Timeout;
let initialized = false;
export const handleInit = async (config?: { url?: URL; SSPayload?: Partial<Session.getSessionSettingsPayload> }) => {
	const settings: Session.sessionSettingsResult | undefined = await getSessionSettings(config ? config.SSPayload : undefined);
	let accountInformation = await updateAccountInformation();

	while (accountInformation === undefined) {
		await new Promise((resolve) => setTimeout(resolve, 100));
		accountInformation = await updateAccountInformation();
	}

	// HANDLE ANNOUNCEMENTS
	if (settings) {
		if (Array.isArray(settings.announcements)) {
			const a = settings.announcements;
			storage.set('announcements', JSON.stringify(a));
		}
		if (settings.pendingInvoices) {
			pendingInvoices.set(settings.pendingInvoices);
		}
	}

	// HANDLE LANGUAGES
	const storeddictDt = storage.get('dictDt') && storage.get('dictDt') != null && storage.get('dictDt') != 'undefined' ? storage.get('dictDt') : undefined;
	if (settings && settings.dictDt && storeddictDt && new Date(settings.dictDt).toUTCString() == new Date(storeddictDt).toUTCString()) {
		await _.LoadLanguage(false);
	} else {
		if (settings && settings.dictDt) {
			storage.set('dictDt', dateConvertToUTCString(settings.dictDt));
		}
		await _.LoadLanguage(true);
	}

	if (
		settings &&
		settings.tokenDt &&
		settings?.isLoggedIn &&
		!settings.tokenDt.startsWith('000') &&
		!location.pathname.toLowerCase().startsWith('/login') &&
		!location.pathname.toLowerCase().startsWith('/register')
	) {
		startSessionExpireCountdown(); //will start a countdown of 20 minutes and expire session if met, any api fetch will reset timer unless it's sessionsettings or refreshtoken
	}

	startSessionUpdate(settings?.isLoggedIn ? true : false);

	if (!initialized) {
		if (document.visibilityState && settings?.isLoggedIn) {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}

		if (settings?.isLoggedIn) {
			initialized = true;
		}
	} else {
		const session = await Promise.all([getSessionSettings()]);
	}

	return settings;
};

let startSessionUpdateStarted = false;
const wait = (ms: number) => new Promise((r) => setTimeout(r, ms));
const repeat = (ms: number, func: VoidFunction) => new Promise((r) => (clearInterval(refreshTmr), (refreshTmr = setInterval(func, ms)), wait(ms).then(r)));
const startSessionUpdate = (isLoggedIn: boolean) => {
	if (startSessionUpdateStarted) return;
	if ((location.pathname.toLowerCase().startsWith('/login') || location.pathname.toLowerCase().startsWith('/register')) && !isLoggedIn) return;
	repeat(50 * 1000, async () => {
		console.log('startSessionUpdate');
		autoLogoff = 'expired';
		if (!isLoggedIn) {
			clearInterval(refreshTmr);
			startSessionUpdateStarted = false;
			return false;
		}
		const session = await Promise.all([getSessionSettings()]);
		if (session === undefined) {
			clearInterval(refreshTmr);
			startSessionUpdateStarted = false;
		}
	});
	startSessionUpdateStarted = true;
};

let hvcTmr: NodeJS.Timeout;
async function handleVisibilityChange(e: Event) {
	clearTimeout(hvcTmr);
	hvcTmr = setTimeout(async () => {
		const _latestLoginStatus = get(latestLoginStatus);
		allowSessionless();
		if (_latestLoginStatus === 200) {
			if (document.visibilityState == 'visible') {
				let ss = await getSessionSettings();
				if (ss && ss?.isLoggedIn === false && !allowSessionless()) {
					await userLogoff({ auto: 'expired', refresh: true, force: true });
				}
				startSessionUpdate(ss?.isLoggedIn ? true : false);
				clearTimeout(tabTmr);
			} else {
				clearInterval(refreshTmr);
				startSessionUpdateStarted = false;
				if (isProduction) {
					tabBlurStartTimerToLogoff();
				}
			}
		} else {
			if (!allowSessionless()) {
				await userLogoff({ auto: 'expired', refresh: true, force: true });
			}
			clearInterval(refreshTmr);
			startSessionUpdateStarted = false;
		}
	}, 1000);
}

let tabTmr: NodeJS.Timeout;
const tabBlurStartTimerToLogoff = () => {
	if (!isProduction) return;
	tabTmr = setTimeout(
		() => {
			userLogoff({ auto: 'expired', refresh: true, force: true }, 'tabBlurStartTimerToLogoff');
		},
		15 * 60 * 1000
	);
};

export const allowSessionless = () => {
	const _page = get(page);
	let allow = false;
	if (_page?.route?.id?.includes('/(login)')) {
		allow = true;
	} else if (_page?.route?.id?.includes('/(register)')) {
		allow = true;
	} else if (_page?.route?.id?.includes('/(public)/mining/pool')) {
		const viewKey = getParam('viewKey');
		const poolID = getParam('poolId');
		const userID = getParam('userID');
		if (viewKey && poolID && userID) {
			allow = true;
		} else {
			allow = false;
		}
	} else if (_page?.route?.id?.includes('/(public)')) {
		allow = true;
	}
	return allow;
};
