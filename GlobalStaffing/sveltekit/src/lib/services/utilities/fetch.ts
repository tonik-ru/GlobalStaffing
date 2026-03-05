import { writable, get, type Writable } from 'svelte/store';
// import fullPageLoader from '$lib/components/loaders/FullpageLoader';
import topPageLoader from '$lib/components/loaders/topPageLoader';
import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
import Storage from './storage';
import { LOCATION_API, allowSessionless } from './urls';
import { userLogoff } from '$lib/components/Login/services';
import { isProduction, sleep } from './general';
import { ModalCreate } from '$lib/components/modals/modalHandler';
import { latestFetchStatus, storeUpdate, route, fetchPendingCount, fetchAPIErrorID, fetchPendingEndpoints } from './stores';
import { gotoAdvanced } from './urls';
import * as Sentry from '@sentry/svelte';
import { accountInformation } from './stores';
import { dateConvertToUTC, dateConvertToUTCString, dateNowUTC, dateNowUTCToString } from './dates';
import { ErrorModalAdd } from '$components/elements/services';
import { RecurringModals } from '$lib/components/modals/recurringModals';

const storage = new Storage();
const modal = new ModalCreate();

const WINDOW = typeof window !== 'undefined' ? window : undefined;
let _cachedSid: string | null = null; // Module-scoped SID cache (persisted to cookie only, not localStorage or window)
let _cachedSidDt: string | null = null; // Module-scoped SID expiry timestamp (persisted to localStorage)
export const clearCachedSid = () => {
	_cachedSid = null;
	_cachedSidDt = null;
	storage.deleteCookie('sid');
	storage.remove('sidDt');
};
export const getCachedSidDt = () => _cachedSidDt;
let _themeID = 0;

interface FetchCacheObject {
	cacheName: string;
	cachePayload: string;
	cacheResponse: string;
	expireSeconds: number;
	cacheExpireUTC: number;
	forceNewCache?: boolean;
}
export const fetchCache: Writable<Array<FetchCacheObject>> = writable([]);
const activeRequests = new Map<string, AbortController[]>();

export async function purgeCacheByEndpoint(actionNames: string | string[]): Promise<void> {
	let urlsToPurge: string[];
	if (typeof actionNames === 'string') {
		urlsToPurge = [handleURL(actionNames)];
	} else {
		urlsToPurge = actionNames.map((name) => handleURL(name));
	}

	let _fetchCache = get(fetchCache);
	const initialLength = _fetchCache.length;
	_fetchCache = _fetchCache.filter((i) => !urlsToPurge.includes(i.cacheName));

	if (_fetchCache.length < initialLength) {
		await storeUpdate(fetchCache, _fetchCache, { replace: true });
	}
}

export const cancelFetch = async (actionName: string) => {
	const normalizedUrl = handleURL(actionName); // Normalize the name first
	const controllers = activeRequests.get(normalizedUrl);
	if (controllers && controllers.length > 0) {
		controllers.forEach((controller) => controller.abort());
		activeRequests.delete(normalizedUrl); // Remove on cancel
	} else {
		console.log(`No active request found to cancel for: ${normalizedUrl}`);
	}
};

function handleURL(actionName = '') {
	if (actionName.startsWith('http')) return actionName;
	actionName = actionName.startsWith('/api/Site/') ? actionName : '/api/Site/' + (actionName.startsWith('/') ? actionName.split('/')[1] : actionName);
	actionName = LOCATION_API + actionName;
	return actionName;
}

let tokenPromise: Promise<string> | null = null;
export const getToken = async () => {
	if (tokenPromise) {
		return tokenPromise;
	}
	tokenPromise = (async () => {
		try {
			await loader(true);
			const coreFetch = new Fetch();
			let sid = '';

			const res = await coreFetch.GETTOKEN('getToken');
			if (!res.ok) {
				throw new Error('Failed to get token');
			}

			if (!WINDOW) return '';

			const token = await res.text();
			await loader(false);
			sid = token;
			_cachedSid = sid;
			_cachedSidDt = dateConvertToUTCString(dateNowUTC() + 60000 * 15); // time + 15 minutes
			storage.setCookie('sid', sid, 60 * 60 * 24);
			storage.set('sidDt', _cachedSidDt);

			// Reset tokenPromise after 1 minute
			setTimeout(() => {
				tokenPromise = null;
			}, 60 * 1000);

			return sid;
		} catch (error) {
			console.error('Error getting token:', error);
			tokenPromise = null;
			throw error;
		}
	})();

	return tokenPromise;
};

declare global {
	interface Window {
		sessionSettings: {
			isLoggedIn: boolean;
		};
	}
}

export class BaseFetch {
	protected static _config(config: RequestInit = {}) {
		let sid = '';
		let lin = '0'; // user logged in
		if (_cachedSid) {
			sid = _cachedSid;
		}

		lin = WINDOW && WINDOW.sessionSettings?.isLoggedIn ? '1' : '0';
		const headers: HeadersInit = {
			'Content-Type': 'application/json'
		};
		if (sid) {
			headers['sid'] = sid;
			headers['lin'] = lin;
		}

		const _config: RequestInit = {
			method: 'POST',
			cache: 'no-cache',
			credentials: 'same-origin',
			headers: headers,
			redirect: 'follow',
			referrerPolicy: 'no-referrer',
			signal: config.signal
		};
		const final = { ..._config, ...config };
		return final;
	}

	protected async handleSessionID() {
		let forceGetSid = false;
		// Restore from persistent storage on page reload (cookie for SID, localStorage for expiry)
		if (!_cachedSidDt) {
			const storedDt = storage.get('sidDt');
			if (storedDt && storedDt != 'undefined') _cachedSidDt = storedDt;
		}
		if (!_cachedSid) {
			const cookieSid = storage.getCookie('sid');
			if (cookieSid) _cachedSid = cookieSid;
		}
		const dateSid = _cachedSidDt && _cachedSidDt != 'undefined' ? dateConvertToUTC(_cachedSidDt) : dateConvertToUTC(new Date(Date.UTC(0, 0, 0, 0, 0, 0)));
		const dateNow = dateNowUTC();
		const resultInMinutes = Math.round((dateSid - dateNow) / 60000);
		if (resultInMinutes < 0) forceGetSid = true;

		if (!forceGetSid && _cachedSid) {
			return;
		} else if (!allowSessionless()) {
			return await getToken();
		}
	}
}

// Fetch class with abort functionality
export class abortFetch extends BaseFetch {
	private controller: AbortController;
	public signal: AbortSignal;

	constructor() {
		super();
		this.controller = new AbortController();
		this.signal = this.controller.signal;
	}

	public abortFetchCall() {
		if (this.controller) {
			this.controller.abort();
			// Create a new controller for any subsequent requests
			this.controller = new AbortController();
			this.signal = this.controller.signal;
		}
	}

	public async POSTJSONSILENT(actionName = '', data: any = null, options?: Fetch.FetchOptions) {
		await this.handleSessionID();
		data = JSON.stringify(data);
		actionName = handleURL(actionName);

		return runFetch(
			actionName,
			BaseFetch._config({
				body: data,
				signal: options?.signal || this.signal
			}),
			true,
			options
		);
	}
}

export class Fetch extends BaseFetch {
	public signal?: AbortSignal;

	public async GETTOKEN(actionName = '') {
		actionName = handleURL(actionName);
		// return runFetch(fetch(actionName, Fetch._config()));
		return runFetch(actionName, BaseFetch._config());
	}

	public async POST(actionName = '', data: any = null, stringify = true, options?: Fetch.FetchOptions) {
		await this.handleSessionID();
		actionName = handleURL(actionName);
		if (stringify) data = JSON.stringify(data);
		const config = BaseFetch._config();

		config.headers = {
			...config.headers,
			'X-Requested-With': 'XMLHttpRequest',
			'Content-Type': 'application/x-www-form-urlencoded'
		};
		config.body = mapData(data);
		options = { ...options, silent: true };
		return runFetch(actionName, config, false, options);
	}

	public async SAVEJSON(actionName = '', data: any = null, initialObject: any = null) {
		await this.handleSessionID();
		actionName = handleURL(actionName);
		if (Array.isArray(data) && data.length == 2) {
			initialObject = data[1]; // sometimes data is sent as one array (example on Button postJson prop), take first object in array as data and second as initialdata
			data = data[0];
		}
		if (initialObject != null) {
			// initialObject is the object that was first loaded before editing and will be used to compare and find changes to assign update statuses
			data = compareObjects(data, initialObject);
		}
		data = JSON.stringify(data);
		return runFetch(actionName, BaseFetch._config({ body: data }));
	}

	public async POSTJSON(actionName = '', data: any = null, options?: Fetch.FetchOptions) {
		// , stringify = true
		await this.handleSessionID();
		actionName = handleURL(actionName);
		data = JSON.stringify(data);
		return runFetch(actionName, BaseFetch._config({ body: data, signal: this.signal }), options?.silent || false, options);
	}
	public async POSTJSONSILENT(actionName = '', data: any = null, options?: Fetch.FetchOptions) {
		await this.handleSessionID();
		data = JSON.stringify(data);
		actionName = handleURL(actionName);

		return runFetch(
			actionName,
			BaseFetch._config({
				body: data,
				signal: options?.signal
			}),
			true,
			options
		);
	}
	public async POSTJSONIGNORESID(actionName = '', data: any = null) {
		// POSTJSONIGNORESID - IGNORE SESSION ID HANDLER
		actionName = handleURL(actionName);
		data = JSON.stringify(data);
		return runFetch(actionName, BaseFetch._config({ body: data }));
	}

	public async POSTFILE(actionName = '', data = null) {
		await this.handleSessionID();
		actionName = handleURL(actionName);

		return runFetch(actionName, { method: 'POST', body: data });
	}

	public async GET(actionName = '') {
		await this.handleSessionID();
		actionName = handleURL(actionName);

		return runFetch(actionName, BaseFetch._config({ method: 'GET' }));
	}

	// native fetch (regular)
	public async fetch(actionName = '', config = {}) {
		return fetch(actionName, config);
	}

	// fetch to middleware expressjs server
	// public async MW(actionName = '', data = null) {
	// 	actionName = actionName.startsWith('/') ? actionName.substring(1) : actionName;
	// 	// actionName = MW + '/' + actionName;
	// 	if (data !== null) {
	// 		return fetch(actionName, Fetch._config({ body: JSON.stringify(data) }));
	// 	}
	// 	return fetch(actionName, Fetch._config());
	// }
}

export const refreshToken = async () => {
	try {
		const url = handleURL('refreshToken');
		const currentSid = _cachedSid;
		// get refreshed sid
		const res = await fetch(url, { method: 'POST', headers: { sid: currentSid || '' } });
		let token;
		let sid;
		if (res.ok) {
			token = await res.text();
			sid = token;
			_cachedSid = sid;
			_cachedSidDt = dateConvertToUTCString(dateNowUTC() + 60000 * 15); // time + 15 minutes
			storage.setCookie('sid', sid, 60 * 60 * 24);
			storage.set('sidDt', _cachedSidDt);
			return sid;
		} else {
			return undefined;
		}
	} catch (ex) {
		return undefined;
	}
};

export let lastActivityTimestamp = writable(dateNowUTC());
export const startSessionExpireCountdown = () => {
	lastActivityTimestamp.set(dateNowUTC());
};

let fetchCount = 0;
const runFetch = async (actionName: string, config: any, silent = false, options?: Fetch.FetchOptions): Promise<any> => {
	const _accountInformation = get(accountInformation);
	let loaderRequested = false;
	const controller = new AbortController(); // Create controller for this request
	if (options?.silent === true) {
		silent = true;
	}
	try {
		await storeUpdate(latestFetchStatus, -1, { replace: true });
		const lastErrorID = get(fetchAPIErrorID);
		const _fetchPendingEndpoints = get(fetchPendingEndpoints);

		// Revised Single Instance Handling
		if (options?.singleInstance) {
			const existingControllers = activeRequests.get(actionName);
			console.log('activeRequests', activeRequests);
			if (existingControllers && existingControllers.length > 0) {
				existingControllers.forEach((existingController) => existingController.abort());
				activeRequests.delete(actionName); // Remove all old ones explicitly
			}
		}

		// Track *all* requests
		const existingControllers = activeRequests.get(actionName) || [];
		existingControllers.push(controller);
		activeRequests.set(actionName, existingControllers);
		config = { ...config, signal: controller.signal }; // Ensure signal is in config

		if (lastErrorID === actionName) {
			return {
				ok: false,
				error: new APIError('Server Error', 500, actionName)
			};
		}

		_fetchPendingEndpoints.push(actionName);
		await storeUpdate(fetchPendingEndpoints, _fetchPendingEndpoints, { replace: true });

		const isSpecialEndpoint =
			actionName.toLowerCase().endsWith('sessionsettings') ||
			actionName.toLowerCase().endsWith('gettransactions') ||
			actionName.toLowerCase().endsWith('gettransactionapprovals') ||
			actionName.toLowerCase().endsWith('refreshtoken') ||
			actionName.toLowerCase().endsWith('getsettingsdata') ||
			actionName.toLowerCase().endsWith('gettoken') ||
			location.pathname.toLowerCase().startsWith('/login');

		if (!isSpecialEndpoint) {
			startSessionExpireCountdown();
		}

		// Check session expiration on each fetch
		const now = dateNowUTC();
		const timeSinceLastActivity = now - get(lastActivityTimestamp);
		// console.log('timeSinceLastActivity, now, lastActivityTimestamp, loggedin?', timeSinceLastActivity, now, get(lastActivityTimestamp), _accountInformation?.isLoggedIn);
		// promptUserOfInactivity(true);
		if (!location.pathname.toLowerCase().startsWith('/login') && !location.pathname.toLowerCase().startsWith('/register') && _accountInformation?.isLoggedIn) {
			if (timeSinceLastActivity >= 60 * 1000 * 19) {
				// 19 minutes
				userLogoff({ auto: true, refresh: true }, 'fetch.ts 442');
			} else if (timeSinceLastActivity >= 60 * 1000 * 10) {
				// 10 minutes
				promptUserOfInactivity(true);
			}
		}

		const hideAnyLoader =
			actionName.toLowerCase().endsWith('sessionsettings') ||
			actionName.toLowerCase().endsWith('gettransactions') ||
			actionName.toLowerCase().endsWith('gettransactionapprovals') ||
			actionName.toLowerCase().endsWith('refreshtoken') ||
			actionName.toLowerCase().endsWith('getsettingsdata') ||
			actionName.toLowerCase().endsWith('gettoken')
				? true
				: false;

		if (!hideAnyLoader) {
			if (!silent) {
				loaderRequested = true;
				fetchCount += 1;
				await storeUpdate(fetchPendingCount, fetchCount, { replace: true });
				await loader(true, actionName);
			} else {
				topPageLoader({ open: true });
			}
		}

		let serveCache = false;
		let cachedResponse: any = undefined;
		let _fetchCache = get(fetchCache);
		if (options && options.cache && !options.forceNewCache && !options.purgeEndpointCache) {
			let _fetchCacheFind: FetchCacheObject | undefined = undefined;
			let index = -1;
			if (config && config.body) {
				index = _fetchCache.findIndex((i) => i.cacheName === actionName && i.cachePayload === config.body);
				_fetchCacheFind = _fetchCache[index];
			}
			if (_fetchCacheFind) {
				let timeNow: number | string = dateNowUTC();
				if (timeNow <= _fetchCacheFind.cacheExpireUTC) {
					serveCache = true;
					cachedResponse = _fetchCacheFind.cacheResponse;
				} else {
					serveCache = false;
					_fetchCache = _fetchCache.splice(index, 1);
					await storeUpdate(fetchCache, _fetchCache);
				}
			} else if (options && options.deepCacheMinutes) {
				const currentDeepCacheObject = storage.get('deepCache') || '{}';
				const cacheKey = encodeURIComponent(actionName + '~~!!body!!~~' + config.body)
					.trim()
					.toLowerCase();
				const currentDeepCacheObjectJSON = JSON.parse(currentDeepCacheObject);
				const deepCacheObject = currentDeepCacheObjectJSON[cacheKey];
				if (deepCacheObject) {
					const timeNow = dateNowUTC();
					if (timeNow <= deepCacheObject.cacheExpireUTC) {
						serveCache = true;
						cachedResponse = deepCacheObject.cacheResponse;
					} else {
						serveCache = false;
						delete currentDeepCacheObject[cacheKey];
						storage.set('deepCache', JSON.stringify(currentDeepCacheObject));
					}
				}
			}
		} else {
			if (options && options.purgeEndpointCache) {
				_fetchCache = _fetchCache.filter((i) => i.cacheName !== actionName);
				await storeUpdate(fetchCache, _fetchCache, { replace: true });
			} else {
				const index = _fetchCache.findIndex((i) => i.cacheName === actionName && i.cachePayload === config.body);
				const _fetchCacheFind = _fetchCache[index];
				if (_fetchCacheFind) {
					_fetchCache = _fetchCache.splice(index, 1);
					await storeUpdate(fetchCache, _fetchCache);
				}
			}
		}

		async function promise() {
			return new Promise(function (resolve) {
				resolve(JSON.parse(cachedResponse));
			});
		}

		let run: Response;
		let runClone: any;

		if (!serveCache) {
			// Slow down fetches in development for a more realistic QA experience
			if (!isProduction) {
				const randomSleep = Math.floor(Math.random() * 200) + 300;
				await sleep(randomSleep);
			}

			try {
				run = await fetch(actionName, {
					...config,
					signal: controller.signal
				});

				if (controller.signal.aborted) {
					throw new Error('Fetch Aborted');
				}

				const contentType = run.headers.get('content-type');
				const contentLength = run.headers?.get('content-length');
				const resIsJSON = contentType?.indexOf('application/json') !== -1 || false;
				const isEmpty = contentLength === '0' || contentLength === null;

				try {
					try {
						runClone = await run.clone().json();
					} catch (error) {
						runClone = await run.clone().text();
					}
				} catch (e) {
					console.error('Failed to parse response:', e);
					runClone = await run.clone().text(); // fallback to raw text
				}

				if (contentType && contentType.indexOf('application/json') !== -1) {
					if (!run.ok) {
						if (!run.headers.get('Content-Type') || !run.headers.get('Content-Type')?.startsWith('application/json')) {
							console.log('Server did not return application/json object');
							return;
						}

						const contentType = run.headers?.get('content-type') ?? 'application/json; charset=utf-8';

						const error = resIsJSON ? await run.clone().json() : await run.clone().text();
						if (error && error.Message && error.Message.toLowerCase() == 'token expired') {
							const rt = await refreshToken();
							if (rt) {
								if (config && config.headers) {
									config.headers.sid = rt;
								} else {
									config = { headers: { sid: rt } };
								}
								run = await runFetch(actionName, config, silent);
							}
						} else if (error && (options?.errorHandler?.customErrorHandler === undefined || options?.errorHandler?.customErrorHandler === false)) {
							if (run.status >= 400 || error?.ID === 'abort' || (Array.isArray(error) && error[0]?.ID === 'abort')) {
								await storeUpdate(fetchAPIErrorID, actionName, { replace: true });
							} else if (lastErrorID === actionName) {
								await storeUpdate(fetchAPIErrorID, '', { replace: true });
							}
							await sessionErrorsHandler(error, actionName, options);
						}
						await storeUpdate(latestFetchStatus, 300, { replace: true });
					} else {
						if (options && options.cache) {
							const contentType = run.headers?.get('content-type') ?? 'application/json; charset=utf-8';
							const resIsJSON = contentType.indexOf('application/json') !== -1;
							const resClone = resIsJSON ? await run.clone().json() : await run.clone().text();
							const _fetchCache = get(fetchCache);
							let timeNow: string | number = dateNowUTC();
							const newCache: FetchCacheObject = {
								cacheName: actionName,
								cachePayload: config.body,
								cacheResponse: JSON.stringify(resClone),
								expireSeconds: options.cacheMaxAgeSeconds || 0,
								cacheExpireUTC: timeNow + (options.cacheMaxAgeSeconds || 0) * 1000
							};
							_fetchCache.push(newCache);
							await storeUpdate(fetchCache, _fetchCache);

							if (options.deepCacheMinutes) {
								let currentDeepCacheObject = storage.get('deepCache') || '{}';
								let currentDeepCacheObjectJSON;

								try {
									currentDeepCacheObjectJSON = JSON.parse(currentDeepCacheObject);
								} catch (e) {
									currentDeepCacheObjectJSON = {};
								}

								if (typeof currentDeepCacheObjectJSON !== 'object' || currentDeepCacheObjectJSON === null) {
									currentDeepCacheObjectJSON = {};
								}

								const cacheKey = encodeURIComponent(actionName + '~~!!body!!~~' + config.body)
									.trim()
									.toLowerCase();

								currentDeepCacheObjectJSON = {
									...currentDeepCacheObjectJSON,
									[cacheKey]: {
										cachePayload: config.body,
										cacheResponse: JSON.stringify(resClone),
										cacheExpireUTC: timeNow + (options.deepCacheMinutes || 0) * 60 * 1000
									}
								};

								storage.set('deepCache', JSON.stringify(currentDeepCacheObjectJSON));
							}
						}

						await storeUpdate(latestFetchStatus, 200, { replace: true });
					}
				}
			} catch (error) {
				if (error instanceof Error && error.name === 'AbortError') {
					return {
						ok: false,
						status: 499, // Client Closed Request
						error: new APIError('Request Aborted', 0, actionName)
					};
				}
				throw error;
			}
		} else {
			run = {
				ok: true,
				status: 200,
				json: async () => await promise()
			} as Response;
		}

		if (run === undefined) {
			run = {
				ok: false,
				status: 500,
				error: new APIError('Server Error', 500, actionName, runClone)
			} as Response;
		} else if (run?.ok === false) {
			run.error = new APIError('Server Error', 500, actionName, runClone);
		}
		return run;
	} catch (error) {
		// Remove this specific controller from the array
		const controllers = activeRequests.get(actionName);
		if (controllers) {
			const index = controllers.indexOf(controller);
			if (index > -1) {
				controllers.splice(index, 1);
			}
			if (controllers.length === 0) {
				activeRequests.delete(actionName);
			}
		}
		if (error instanceof Error && error.name === 'AbortError') {
			return {
				ok: false,
				status: 499, // Client Closed Request
				error: new APIError('Request Aborted', 0, actionName)
			};
		}
		console.error('Fetch error 693:', JSON.stringify(error));
		throw error;
	} finally {
		// Remove this specific controller from the array
		const controllers = activeRequests.get(actionName);
		if (controllers) {
			const index = controllers.indexOf(controller);
			if (index > -1) {
				controllers.splice(index, 1);
			}
			if (controllers.length === 0) {
				activeRequests.delete(actionName);
			}
		}
		if (loaderRequested) {
			fetchCount -= 1;
			if (fetchCount < 0) fetchCount = 0;
			await storeUpdate(fetchPendingCount, fetchCount, { replace: true });
			await loader(false);
		} else if (silent) {
			topPageLoader({ open: false });
		}

		const _fetchPendingEndpoints = get(fetchPendingEndpoints);
		_fetchPendingEndpoints.splice(_fetchPendingEndpoints.indexOf(actionName), 1);
		await storeUpdate(fetchPendingEndpoints, _fetchPendingEndpoints, { replace: true });
	}
};

const sessionErrorsHandler = async (error: any, actionName: string, options?: Fetch.FetchOptions) => {
	const _route = get(route);
	const recurringModals = new RecurringModals();
	if (_route?.params?.ignoreErrors !== undefined) return;

	if (!error) return;
	if (error.Message) {
		if (error.Message.toLowerCase() === 'session expired') {
			await userLogoff({ auto: true }, JSON.stringify(error));
		} else if (error.Message.toLowerCase() === 'account kyc block') {
			await userLogoff({ auto: true }, JSON.stringify(error));
		} else if (error.Message.toLowerCase() === 'not allowed') {
			modal.modalKind = '';
			modal.modalOpen = true;
			modal.modalTitle = 'Missing Permissions';
			modal.modalText = 'Your user is missing permissions to view this page. Please check with your account manager or contact our support team.';
			modal.modalProps = {
				kind: 'full',
				actionText: 'Contact Support',
				icon: '/nopack/animated-error',
				allowTopClose: false
			};
			modal.modalOnSubmit = () => location.replace('/helpdesk');
			if (_route.modalComponent.modals <= 1) {
				modal.modalOnClose = () => location.replace('/');
			}
			modal.create();
		}
	} else {
		let processError = true;

		if (Array.isArray(error) && error[0]?.ID === 'confirmation') {
			processError = false;
		} else if (error?.errors && Array.isArray(error.errors) && error.errors[0]?.ID === 'confirmation') {
			processError = false;
		}

		let errorTitle = '';
		let errorMessage = '';
		let errorDetails = '';
		let errorData: Array<iDataItem> | undefined = undefined;
		let errorOnClose: (() => void | Promise<void>) | undefined = undefined;
		let infoError = false;

		if (Array.isArray(error) && error[0]?.Value4) {
			infoError = true;
		}

		if (processError) {
			if (error.errors && error.errors.length > 0) {
				// modal.modalData = error.errors;
				errorDetails = JSON.stringify(error.errors);
				errorData = error.errors;
				errorTitle = 'Error Occurred';
			} else if (!Array.isArray(error) && error.Value) {
				// modal.modalText = error.Value;
				errorMessage = error.Value;
			} else if (Array.isArray(error)) {
				// modal.modalData = error;
				errorDetails = JSON.stringify(error);
				errorMessage = error[0]?.Value ?? '';
				errorData = error;
				errorTitle = 'Error Occurred';
			} else {
				// modal.modalTitle = 'Error Occurred';
				// modal.modalText = JSON.stringify(error);
				errorDetails = JSON.stringify(error);
				errorTitle = 'Error Occurred';
				errorData = error;
			}

			// modal.modalKind = 'error';
			// modal.modalOpen = true;
			if (options?.errorHandler?.onErrorClose) {
				// modal.modalOnClose = (options.errorHandler.onErrorClose, fetchAPIErrorID.update((n) => ''));
				errorOnClose = () => {
					options?.errorHandler?.onErrorClose?.();
					fetchAPIErrorID.update((n) => '');
				};
			} else {
				// modal.modalOnClose = () => {
				// 	fetchAPIErrorID.update((n) => '');
				// };
				errorOnClose = () => {
					fetchAPIErrorID.update((n) => '');
				};
			}

			// await modal.create();
			if (!infoError) {
				ErrorModalAdd({
					id: 'error-' + actionName,
					title: errorTitle,
					message: errorMessage,
					errorData: errorData,
					details: errorDetails,
					onClose: errorOnClose,
					critical: true
				});
			} else {
				await recurringModals.hellobar_error({ open: true, type: 'error', title: errorTitle, message: errorMessage });
			}

			// sentry report error
			try {
				if (Sentry && isProduction) {
					Sentry.captureException(new Error(`API request failed: ${JSON.stringify(error)}`));
				}
			} catch (error) {
				console.error('Sentry error:', error);
			}
		} else {
			await storeUpdate(fetchAPIErrorID, '', { replace: true });
		}
	}
};

const loader = async (open: boolean, identifier?: string) => {
	await bbaLoaderComponent({ open: open, identifier: identifier });
};

function compareObjects(newArray: any, initialArray: any) {
	/* Public Enum eStatus
        Invalid = 0
        Existing = 1
        NewAdded = 2
        Updated = 3
        Deleted = 4
    End Enum*/
	let a = initialArray;
	let b = newArray;
	const isDictionary = initialArray.constructor == Object ? true : false;
	if (isDictionary) {
		a = Object.entries(initialArray);
		b = Object.entries(newArray);
	}
	for (const i in a) {
		if (a[i][1] != null && typeof a[i][1] == 'object') {
			findObjectByType(a[i][1], b[i][1]);
		} else if (a[i][1] != null && typeof a[i][1] != 'object') {
			if (newArray['status'] == undefined) break;
			if (b[i] != undefined && b[i][1] != undefined) {
				if (a[i][1] !== b[i][1] || a.length != b.length) {
					if (newArray['status'] != 4 && newArray['status'] != 2) {
						// not deleted and not new
						newArray['status'] = 3;
						break;
					}
				}
			}
		}
	}
	return newArray;
}
function findObjectByType(obj: any, newObj: any) {
	if (obj == null) return;
	const a = Object.entries(obj);
	const b = newObj != undefined ? Object.entries(newObj) : [];
	for (const i in a) {
		if (a[i][1] != null && typeof a[i][1] == 'object') {
			findObjectByType(a[i][1], b[i][1]);
		} else if (a[i][1] != null && typeof a[i][1] != 'object') {
			if (obj['status'] == undefined) break;
			if (b[i] != undefined && b[i][1] != undefined) {
				if (a[i][1] !== b[i][1] || a.length != b.length) {
					if (newObj['status'] != 4 && newObj['status'] != 2) {
						// not deleted and not new
						newObj['status'] = 3;
						break;
					}
				}
			}
		}
	}
}
function mapData(data: any) {
	if (data) {
		const params =
			typeof data == 'string'
				? data
				: Object.keys(data)
						.map(function (k) {
							return encodeURIComponent(k) + '=' + encodeURIComponent(data[k]);
						})
						.join('&');
		return params;
	} else {
		return '';
	}
}

export default new Fetch();

export class APIError extends Error {
	constructor(
		message: string,
		public readonly statusCode: number,
		public readonly endpoint: string,
		public readonly responseData?: any
	) {
		super(message);
		this.name = 'APIError';
	}
}

const promptUserOfInactivity = (show: boolean) => {
	userInactivePromptStore.set(show);
};
export const userInactivePromptStore = writable(false);

/*
Public Enum eStatus
    Invalid = 0
    Existing = 1
    NewAdded = 2
    Updated = 3
    Deleted = 4
End Enum
*/
