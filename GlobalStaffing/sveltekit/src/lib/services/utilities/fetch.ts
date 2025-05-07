import { writable, get, type Writable } from 'svelte/store';
// import fullPageLoader from '$lib/components/loaders/FullpageLoader';
import topPageLoader from '$lib/components/loaders/topPageLoader';
import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
import Storage from './storage';
import { LOCATION_API } from './urls';
import { userLogoff } from '$lib/components/Login/services';
import { isProduction, sleep } from './general';
import { ModalCreate } from '$lib/components/modals/modalHandler';
import { latestFetchStatus, storeUpdate, route, fetchPendingCount, fetchAPIErrorID, fetchPendingEndpoints } from './stores';
import { gotoAdvanced } from './urls';
import * as Sentry from '@sentry/svelte';

const storage = new Storage();
const modal = new ModalCreate();
// const recurringModals = new RecurringModals();

const WINDOW = typeof window !== 'undefined' ? window : undefined;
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
// const activeRequests = new Map<string, { controller: AbortController; promise: Promise<any> }>();
// Modified map to store only controllers, keyed by normalized URL
const activeRequests = new Map<string, AbortController>();
// Add a map to track in-flight requests by their endpoint+payload
const inFlightRequests = new Map<string, Promise<any>>();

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
	const controller = activeRequests.get(normalizedUrl);
	if (controller) {
		console.log(`Cancelling request for: ${normalizedUrl}`);
		controller.abort();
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

export const getToken = async () => {
	await loader(true);
	const coreFetch = new Fetch();
	let sid = '';
	const res = await coreFetch.GETTOKEN('getToken');
	let token;
	if (res.ok) {
		if (!WINDOW) return;
		token = await res.text();
		await loader(false);
		sid = token;
		storage.set('sid', sid);
		storage.setCookie('sid', sid, 60 * 60 * 24);
		storage.set('sidDt', new Date(new Date().getTime() + 60000 * 15).toUTCString()); // time + 15 minutes
		WINDOW['sid'] = sid;
	}
	return sid;
};

// Type definitions

// Track active requests for singleInstance handling

declare global {
	interface Window {
		sid: string | null;
		sessionSettings: {
			isLoggedIn: boolean;
		};
	}
}

// Base class for fetch functionality
export class BaseFetch {
	protected static _config(config: RequestInit = {}) {
		let sid = '';
		let lin = '0'; // user logged in
		if (WINDOW && WINDOW['sid']) {
			sid = WINDOW['sid'];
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
		let sid;
		let forceGetSid = false;
		const sidDt = storage.get('sidDt');
		const dateSid = sidDt && sidDt != 'undefined' ? new Date(sidDt).getTime() : new Date(Date.UTC(0, 0, 0, 0, 0, 0)).getTime();
		const dateNow = new Date().getTime();
		const resultInMinutes = Math.round((dateSid - dateNow) / 60000);
		if (resultInMinutes < 0) forceGetSid = true;

		if (!forceGetSid && WINDOW && WINDOW.sid) {
			return;
		} else if (!forceGetSid && storage.get('sid')) {
			sid = storage.get('sid');
			if (WINDOW) {
				WINDOW.sid = sid;
			}
			return;
		} else {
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

// Main Fetch class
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
		let currentSid;
		if (WINDOW && WINDOW['sid']) {
			currentSid = WINDOW['sid'];
		} else if (storage.get('sid')) {
			currentSid = storage.get('sid');
		}
		// get refreshed sid
		const res = await fetch(url, { method: 'POST', headers: { sid: currentSid || '' } });
		let token;
		let sid;
		if (res.ok) {
			token = await res.text();
			sid = token;
			storage.set('sid', sid);
			storage.setCookie('sid', sid, 60 * 60 * 24);
			storage.set('sidDt', new Date(new Date().getTime() + 60000 * 15).toUTCString()); // time + 15 minutes
			if (WINDOW) {
				window['sid'] = sid;
			}
			return sid;
		} else {
			return undefined;
		}
	} catch (ex) {
		return undefined;
	}
};

let expireTmr: NodeJS.Timeout;
export const startSessionExpireCountdown = () => {
	clearTimeout(expireTmr);
	expireTmr = setTimeout(
		() => {
			userLogoff({ auto: true });
		},
		60 * 1000 * 19
	);
	//19 minutes // 1140000
};

let fetchCount = 0;
const runFetch = async (actionName: string, config: any, silent = false, options?: Fetch.FetchOptions): Promise<any> => {
	let loaderRequested = false;
	const controller = new AbortController(); // Create controller for this request

	try {
		await storeUpdate(latestFetchStatus, -1, { replace: true });
		const lastErrorID = get(fetchAPIErrorID);
		const _fetchPendingEndpoints = get(fetchPendingEndpoints);

		// Handle single instance requests
		if (options?.singleInstance) {
			const existingController = activeRequests.get(actionName);
			if (existingController) {
				console.log(`SingleInstance: Aborting previous request for ${actionName}`);
				existingController.abort();
			}
			// Always track this new controller
			activeRequests.set(actionName, controller);
		} else if (!activeRequests.has(actionName)) {
			// Only track if not already tracked
			activeRequests.set(actionName, controller);
		}

		// Ensure signal is passed to config
		config = { ...config, signal: controller.signal };

		// Check cache before tracking the request or showing loaders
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
				let timeNow: number | string = new Date().toUTCString();
				timeNow = new Date(timeNow).getTime();
				if (timeNow <= _fetchCacheFind.cacheExpireUTC) {
					// Cache is valid, serve it without proceeding with request setup
					await storeUpdate(latestFetchStatus, 200, { replace: true });
					return {
						ok: true,
						status: 200,
						json: async () => JSON.parse(_fetchCacheFind.cacheResponse)
					} as Response;
				} else {
					// Cache expired, remove it
					serveCache = false;
					_fetchCache = _fetchCache.splice(index, 1);
					await storeUpdate(fetchCache, _fetchCache);
				}
			}
		} else if (options && options.purgeEndpointCache) {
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

		// Check for identical in-flight requests (same endpoint + same payload)
		const requestKey = `${actionName}:${config.body || ''}`;
		const pendingRequest = inFlightRequests.get(requestKey);
		if (pendingRequest && !options?.forceNewCache) {
			console.log(`Reusing in-flight request for: ${requestKey}`);
			// Return a promise that resolves to a fresh Response object that can be read independently
			return pendingRequest.then((response) => {
				// If it's a standard Response object with a body that can be cloned
				if (response instanceof Response && response.bodyUsed === false) {
					return response.clone();
				}
				// Otherwise (e.g., it's our custom error response or already consumed), return as is
				return response;
			});
		}

		// Create a new promise for this request
		const requestPromise = (async () => {
			try {
				// Track *all* requests only if we're not serving from cache
				// This line was redundant and potentially problematic
				// activeRequests.set(actionName, controller);
				// config = { ...config, signal: controller.signal }; // Ensure signal is in config

				if (lastErrorID === actionName) {
					return {
						ok: false,
						error: new APIError('Server Error', 500, actionName)
					};
				}

				_fetchPendingEndpoints.push(actionName);
				await storeUpdate(fetchPendingEndpoints, _fetchPendingEndpoints, { replace: true });

				if (
					!isProduction ||
					(!actionName.toLowerCase().endsWith('sessionsettings') &&
						!actionName.toLowerCase().endsWith('gettransactions') &&
						!actionName.toLowerCase().endsWith('gettransactionapprovals') &&
						!actionName.toLowerCase().endsWith('refreshtoken') &&
						!actionName.toLowerCase().endsWith('gettoken') &&
						!location.pathname.toLowerCase().startsWith('/login'))
				) {
					startSessionExpireCountdown();
				}

				const hideAnyLoader =
					actionName.toLowerCase().endsWith('sessionsettings') ||
					actionName.toLowerCase().endsWith('gettransactions') ||
					actionName.toLowerCase().endsWith('gettransactionapprovals') ||
					actionName.toLowerCase().endsWith('refreshtoken') ||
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

				// From this point on, we're making a network request
				let run: Response;
				let runClone: any;

				try {
					// Slow down fetches in development for a more realistic QA experience
					if (!isProduction) {
						const randomSleep = Math.floor(Math.random() * 200) + 300;
						await sleep(randomSleep);
					}

					// Ensure we pass the signal through to the actual fetch call
					run = await fetch(actionName, config);

					if (controller.signal.aborted) {
						// Already aborted, likely by cancelFetch or singleInstance
						throw new Error('Fetch Aborted'); // Throw to be caught below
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
							console.log('Fetch error', error);
							if (error && error.Message && error.Message.toLowerCase() == 'token expired') {
								const rt = await refreshToken();
								if (rt) {
									storage.set('sid', rt);
									storage.setCookie('sid', rt, 60 * 60 * 24);
									storage.set('sidDt', new Date(new Date().getTime() + 60000 * 15).toUTCString());
									if (WINDOW) {
										WINDOW['sid'] = rt;
									}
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
								await sessionErrorsHandler(error, options);
							}
							await storeUpdate(latestFetchStatus, 300, { replace: true });
						} else {
							if (options && options.cache) {
								const contentType = run.headers?.get('content-type') ?? 'application/json; charset=utf-8';
								const resIsJSON = contentType.indexOf('application/json') !== -1;
								const resClone = resIsJSON ? await run.clone().json() : await run.clone().text();
								const _fetchCache = get(fetchCache);
								let timeNow: string | number = new Date().toUTCString();
								timeNow = new Date(timeNow).getTime();
								const newCache: FetchCacheObject = {
									cacheName: actionName,
									cachePayload: config.body,
									cacheResponse: JSON.stringify(resClone),
									expireSeconds: options.cacheMaxAgeSeconds || 0,
									cacheExpireUTC: timeNow + (options.cacheMaxAgeSeconds || 0) * 1000
								};
								_fetchCache.push(newCache);
								await storeUpdate(fetchCache, _fetchCache);
							}

							await storeUpdate(latestFetchStatus, 200, { replace: true });
						}
					}
				} catch (error) {
					if (error instanceof Error && error.name === 'AbortError') {
						console.log('Fetch aborted by signal:', actionName);
						return {
							ok: false,
							status: 499, // Client Closed Request
							error: new APIError('Request Aborted', 0, actionName)
						};
					}
					throw error;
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
			} finally {
				// Clean up in-flight request when done
				inFlightRequests.delete(requestKey);

				// Only remove from activeRequests if this controller is still the one registered
				if (activeRequests.get(actionName) === controller) {
					activeRequests.delete(actionName);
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
				const index = _fetchPendingEndpoints.indexOf(actionName);
				if (index !== -1) {
					_fetchPendingEndpoints.splice(index, 1);
					await storeUpdate(fetchPendingEndpoints, _fetchPendingEndpoints, { replace: true });
				}
			}
		})();

		// Store the promise for potential reuse
		inFlightRequests.set(requestKey, requestPromise);

		return requestPromise;
	} catch (error) {
		activeRequests.delete(actionName); // Final cleanup for the request
		if (error instanceof Error && error.name === 'AbortError') {
			console.log('Fetch aborted by signal:', actionName);
			return {
				ok: false,
				status: 499, // Client Closed Request
				error: new APIError('Request Aborted', 0, actionName)
			};
		}
		console.error('Fetch error:', error);
		throw error;
	}
};

const sessionErrorsHandler = async (error: any, options?: Fetch.FetchOptions) => {
	const _route = get(route);

	if (_route?.params?.ignoreErrors !== undefined) return;

	if (!error) return;
	if (error.Message) {
		if (error.Message.toLowerCase() === 'session expired') {
			await userLogoff({ auto: true });
			// redirectToLogin(true);
		} else if (error.Message.toLowerCase() === 'account kyc block') {
			await userLogoff({ auto: true });
			// redirectToLogin(true);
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

		if (processError) {
			if (error.errors && error.errors.length > 0) {
				modal.modalData = error.errors;
			} else if (!Array.isArray(error) && error.Value) {
				modal.modalText = error.Value;
			} else if (Array.isArray(error)) {
				modal.modalData = error;
			} else {
				modal.modalTitle = 'Error Occurred';
				modal.modalText = JSON.stringify(error);
			}

			modal.modalKind = 'error';
			modal.modalOpen = true;
			if (options?.errorHandler?.onErrorClose) {
				modal.modalOnClose = (options.errorHandler.onErrorClose, fetchAPIErrorID.update((n) => ''));
			} else {
				modal.modalOnClose = () => {
					fetchAPIErrorID.update((n) => '');
				};
			}
			await modal.create();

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

const redirectToLogin = (hard = false) => {
	if (!location.pathname.toLowerCase().startsWith('/login')) {
		// location.replace('/login');
		if (hard) {
			location.replace('/login');
		} else {
			gotoAdvanced('/login');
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

/*
Public Enum eStatus
    Invalid = 0
    Existing = 1
    NewAdded = 2
    Updated = 3
    Deleted = 4
End Enum
*/
