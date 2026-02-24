import { isProduction, isServerMode } from '$lib/services/utilities/general';
import { goto, pushState } from '$app/navigation';
import { page } from '$app/stores';
import { themeData, themeID, domains, route } from './stores';
import Theme from '../misc/themes';
import { updateStatusBarColor } from '../misc/statusBarColor';
import { get } from 'svelte/store';

export const resolveDomain = async () => {
	let _domainsStore = get(domains);
	let _domains = [] as Session.domains;
	if (!_domainsStore.length) {
		_domains = typeof process.env.DOMAINS === 'object' ? process.env.DOMAINS : ([] as Session.domains);
		domains.set(_domains);
	}
	const locationOrigin = typeof window === 'undefined' ? '' : window.location.origin;
	const matchedDomain = _domains.find((i) => i.domain === locationOrigin) ?? { id: 2, name: '', domain: '', api: '', meta_content: '' };
	const resolvedThemeID = Number(matchedDomain.id || get(themeID) || 2);
	const themeSettings: Theme = new Theme(resolvedThemeID);
	const _themeName = matchedDomain.name ?? '';
	const _themeDomain = matchedDomain.domain ?? '';
	const _themeAPI = matchedDomain.api ?? '';
	const metaContent = matchedDomain.meta_content ?? '';

	themeData.update((value) => {
		value.defaults.bgPanelsColor = themeSettings.bgPanelsColor;
		value.defaults.statusBarColor = themeSettings.statusBarColor;
		value.domain.domain = _themeDomain;
		value.domain.name = _themeName;
		value.domain.id = resolvedThemeID;
		value.domain.api = _themeAPI;
		value.domain.meta.content = metaContent;
		return value;
	});
	updateStatusBarColor();
};

resolveDomain();

const _themeData = get(themeData);
const locationDomain = typeof window === 'undefined' ? '' : isProduction && !isServerMode ? _themeData.domain.domain : '';
const locationHostname = typeof window === 'undefined' ? '' : window.location.hostname;
// const isNGROK = locationHostname.indexOf('ngrok') > -1;
// const locationDomain = locationHostname ? locationHostname.split('.').slice(-2).join('.') : '';
const locationDomainAPI = _themeData.domain.api + '/v1';
// export const LOCATION_API = isProduction && !isServerMode ? `${locationDomainAPI}` : isServerMode ? 'https://localhost:44339' : 'https://www.globaltest.com/v1';
export const LOCATION_API = isProduction && !isServerMode ? `${locationDomainAPI}` : isServerMode ? 'https://localhost:44339' : locationDomainAPI;

export const LOCALHOST = 'http://localhost:5555';
export const LOCATION_ORIGIN = typeof location !== 'undefined' ? location.origin : '';

export const gotoAdvanced = async (
	path: string | URL,
	params: Dictionary<any> = {},
	opts:
		| ({
				replaceState?: boolean;
				noScroll?: boolean;
				keepFocus?: boolean;
				state?: any;
				invalidateAll?: boolean;
		  } & { replaceParams?: boolean } & { preserveParams?: string[] }) // replaceParams will remove all existing parameters and replace with new or non if empty provided
		| undefined = undefined
) => {
	let goToPath: string | URL = path;
	if (params !== undefined) {
		if (opts && !Array.isArray(opts?.preserveParams)) opts.preserveParams = [];

		// Get the base path without query string
		let makePath = '';
		if (typeof goToPath === 'string' && goToPath !== '') {
			// Remove any query string from the path
			makePath = goToPath.split('?')[0];
		} else if (typeof goToPath !== 'string') {
			makePath = goToPath.pathname;
		} else if (window) {
			makePath = window.location.pathname;
		}

		// Create a clean array for parameters
		const paramPairs: string[] = [];

		// Add existing parameters if not replacing
		if (!opts?.replaceParams && window && window.location.search) {
			const currentParams = new URLSearchParams(window.location.search);
			currentParams.forEach((value, key) => {
				if (key.includes('http') || key.includes('://') || key.includes('%2F')) {
					return;
				}

				// Only preserve parameters if they're in the preserveParams array
				if (!opts?.preserveParams?.length || opts.preserveParams.includes(key)) {
					// Check if this parameter will be overwritten by new params
					if (!(key in params)) {
						paramPairs.push(`${key}=${value}`);
					}
				}
			});
		}

		// Add new parameters
		Object.keys(params).forEach((key) => {
			// Skip keys that look like encoded URLs
			if (key.includes('http') || key.includes('://') || key.includes('%2F')) {
				return;
			}

			// Add valid parameters that aren't undefined/null
			if (params[key] !== undefined && params[key] !== 'undefined' && params[key] !== null && params[key] !== 'null') {
				paramPairs.push(`${key}=${params[key]}`);
			}
		});

		// Construct the final URL
		goToPath = paramPairs.length > 0 ? `${makePath}?${paramPairs.join('&')}` : makePath;
	}

	// DISABLE AUTO SCROLL BY DEFAULT, UNLESS IT'S SPECIFIED AS TRUE
	const finalOpts = opts || {};
	if (!finalOpts.hasOwnProperty('noScroll')) {
		finalOpts.noScroll = false;
	}
	await goto(goToPath, finalOpts);
};

const getRawQueryString = (url) => {
	const rawQueryString = url.slice(url.indexOf('?') + 1);
	return rawQueryString;
};

const parseQueryString = (queryString) => {
	const params = {};
	const pairs = queryString.split('&');

	for (const pair of pairs) {
		const [key, value] = pair.split('=');
		params[key] = value;
	}

	return params;
};

export const getEntries = (params?: URLSearchParams, spread = false) => {
	if (!params) {
		params = new URLSearchParams(window.location.search);
	}
	const entries: any = spread ? {} : [];
	const url = params.toString();
	const rawQueryString = getRawQueryString(url);
	const parameters = parseQueryString(rawQueryString);

	// NOT USING params.entries()) because it decrypts parameters which is not what we want, URLSearchParams always decrypts parameters
	for (const key in parameters) {
		if (parameters.hasOwnProperty(key)) {
			//   console.log(key, params[key]);
			if (spread && !Array.isArray(entries)) {
				entries[key] = parameters[key];
			} else {
				entries.push({ [key]: parameters[key] });
			}
		}
	}
	// for (const entry of params.entries()) {
	// 	if (spread && !Array.isArray(entries)) {
	// 		entries[entry[0]] = entry[1];
	// 	} else {
	// 		entries.push({ [entry[0]]: entry[1] });
	// 	}
	// }
	return entries;
};

export const getParam = (key: string) => {
	const url = window.location;
	const params = new URLSearchParams(url.search);
	// return params.getAll(key);
	const entries = getEntries(params, true);
	return entries[key];
};

export const returnURLSearchParams = (urlSearch?) => {
	const url = urlSearch ? urlSearch : location.href;
	const rawQueryString = getRawQueryString(url);
	const params = new URLSearchParams(rawQueryString);

	return params;
};

export const getAllParams = (spread = true, urlSearch?) => {
	const url = urlSearch ? urlSearch : location.href;
	const rawQueryString = getRawQueryString(url);
	const params = new URLSearchParams(rawQueryString);

	return getEntries(params, spread);
};

export const deleteParam = (key: string, spread = false) => {
	const url = window.location;
	const params = new URLSearchParams(url.search);
	params.delete(key);
	const currentParams = url.search.startsWith('?') ? url.search.substring(1) : url.search;
	const newParams = params.toString();
	if (currentParams === newParams) {
		return getEntries(params, spread);
	}

	// Update route store
	route.update((r) => {
		r.params = getEntries(params, true);
		return r;
	});

	// Update the actual URL
	const newPath = `${window.location.pathname}${newParams ? '?' + newParams : ''}`;
	if (window.history) {
		window.history.replaceState({ ...window.history.state }, '', newPath);
	}
	return getEntries(params, spread);
};

type ParamsObject = {
	[key: string]: string | number | Array<any> | object | null; // can be string|number value or array
};
export const deleteParams = (params: Dictionary<any> | string[], spread = false) => {
	if (typeof window === 'undefined') return [];

	const urlParams = new URLSearchParams(window.location.search);
	let hasChanges = false;
	if (Array.isArray(params)) {
		params.forEach((key) => {
			if (urlParams.has(key)) {
				urlParams.delete(key);
				hasChanges = true;
			}
		});
	} else {
		Object.keys(params).forEach((key) => {
			const paramValue = params[key];
			const currentValue = urlParams.get(key);

			if (Array.isArray(paramValue)) {
				if (paramValue.some((val) => String(val) === currentValue)) {
					urlParams.delete(key);
					hasChanges = true;
				}
			} else if (paramValue !== undefined && paramValue !== null) {
				if (String(paramValue) === currentValue) {
					urlParams.delete(key);
					hasChanges = true;
				}
			} else if (urlParams.has(key)) {
				urlParams.delete(key);
				hasChanges = true;
			}
		});
	}

	if (hasChanges) {
		const newSearch = urlParams.toString();
		const newPath = `${window.location.pathname}${newSearch ? '?' + newSearch : ''}`;

		route.update((r) => {
			r.params = getEntries(urlParams, true);
			return r;
		});

		if (window.history) {
			window.history.replaceState({ ...window.history.state }, '', newPath);
		}
	}

	return getEntries(urlParams, spread);
};

export const pushParams = (passParams: URLSearchParams | undefined = undefined) => {
	const url = window.location;
	let urlSearch = url.search;
	const params = passParams ? passParams : new URLSearchParams(urlSearch);
	const newParams = params.toString();
	if (urlSearch && !passParams) {
		urlSearch = urlSearch.startsWith('?') ? urlSearch.substring(1) : urlSearch;
		if (urlSearch === newParams) return;
	}
	// return history.pushState({}, '', decodeURIComponent(`${window.location.pathname}${newParams ? '?' : ''}${params}`));
	return pushState(decodeURIComponent(`${window.location.pathname}${newParams ? '?' : ''}${params}`), { replaceState: false, noScroll: true });
};

export const removeURLQuery = (query: string) => {
	// will discontinue!!! use deleteParam or URLParams instead
	let url = window.location.href.split('?')[0] + '?';
	const sPageURL = decodeURIComponent(window.location.search.substring(1)),
		sURLVariables = sPageURL.split('&');
	let sParameterName, i;

	for (i = 0; i < sURLVariables.length; i++) {
		if (!sURLVariables[i]) continue;
		sParameterName = sURLVariables[i].split('=');
		if (sParameterName[0] != query) {
			url = url + sParameterName[0] + '=' + sParameterName[1] + '&';
		}
	}
	const newURL = url.substring(0, url.length - 1);
	if (window.history) {
		// history.pushState({}, '', newURL);
		pushState(newURL, { replaceState: false, noScroll: true });
	}
	return newURL;
};

export class URLParams {
	params = new URLSearchParams(window.location.search);

	getParams = () => {
		return (this.params = new URLSearchParams(window.location.search));
	};

	getParam = (key: string) => {
		return this.params.get(key);
	};

	set = (key: string, value: string | number | Array<any> | null | undefined) => {
		if (Array.isArray(value) && value.length && typeof value[0] === 'string' && value[0].indexOf(',') > -1) {
			const fixArray0 = value[0].split(',');
			value = value.splice(1);
			value = [...fixArray0, ...value];
		}
		let existing: any = this.params.getAll(key);
		if (Array.isArray(existing) && existing.length == 1) {
			existing = existing[0].split(',');
		}
		if (typeof value != 'object' && value) {
			this.params.set(key, value.toString());
		} else if (Array.isArray(value) && value.length && value.toString() !== '') {
			value = [...new Set(value)];

			this.params.set(key, value.join(','));
		} else if ((typeof value != 'object' && !value) || (Array.isArray(value) && !value.length)) {
			// Silently delete without triggering navigation - navigation happens on push()
			this.params.delete(key);
		}
	};

	append = (key: string, value: string | any[]) => {
		if (typeof value != 'object' && value) {
			this.params.set(key, value);
		} else if (Array.isArray(value) && value.length && value.toString() !== '') {
			this.params.set(key, value.join(','));
		}
	};

	delete = (key: string) => {
		this.params.delete(key);
		route.update((r) => {
			r.params = getEntries(this.params, true);
			return r;
		});

		const newParams = this.params.toString();
		const newPath = `${window.location.pathname}${newParams ? '?' + newParams : ''}`;
		goto(newPath, { noScroll: true });
	};

	deleteTrace = (key: string) => {
		this.params.delete(key);
		let locationSearch = window.location.search;
		const newParams = this.params.toString();
		if (locationSearch) {
			locationSearch = locationSearch.startsWith('?') ? locationSearch.substring(1) : locationSearch;
			if (locationSearch === newParams) return;
		}

		route.update((r) => {
			r.params = getEntries(this.params, true);
			return r;
		});
		const newPath = `${window.location.pathname}${newParams ? '?' + newParams : ''}`;
		goto(newPath, { replaceState: true, noScroll: true });
	};

	deleteAll = () => {
		const keysForDel: string[] = [];
		this.params.forEach((value, key) => {
			keysForDel.push(key);
		});

		keysForDel.forEach((key) => {
			this.params.delete(key);
		});
		this.push();
		// Update route store
		route.update((r) => {
			r.params = getEntries(this.params, true);
			return r;
		});
	};

	entries = (spread = false) => {
		return getEntries(this.params, spread);
	};

	push = (replaceState = false, invalidateAll = false) => {
		let locationSearch = window.location.search;
		const newParams = this.params.toString();
		if (locationSearch) {
			locationSearch = locationSearch.startsWith('?') ? locationSearch.substring(1) : locationSearch;
			if (locationSearch === newParams) return;
		}

		// Update route store
		route.update((r) => {
			r.params = getEntries(this.params, true);
			return r;
		});

		// Apply changes to URL
		const newPath = `${window.location.pathname}${newParams ? '?' + newParams : ''}`;
		if (invalidateAll) {
			goto(newPath, { replaceState, noScroll: true });
		} else {
			// window.history.pushState({}, '', newPath);
			pushState(newPath, { replaceState: false, noScroll: true });
		}
		return newPath;
	};
}

export const reservedURLParameters = {
	payment_wizard_key: 'w',
	payment_wizard_value: { pay: 'pay', transfer: 'transfer', withdraw: 'withdraw' },
	payment_wizard_source_key: 's',
	payment_wizard_destination_key: 'd',

	accounts_wizard_key: 'w',
	accounts_wizard_value: { wallet: 'wallet' },

	account_id_key: 'aid'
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
