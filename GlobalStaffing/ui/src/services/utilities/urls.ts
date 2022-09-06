import { isProduction, isServerMode } from "./general";

export const LOCATION_API = isProduction && !isServerMode ? '/v1' : isServerMode ? "https://localhost:44339" : 'https://www.globaltest.com/v1';
export const LOCALHOST = 'http://localhost:5555';
export const LOCATION_ORIGIN = location.origin;
export const MW = isProduction ? 'https://172.20.100.91:5557' : 'http://localhost:5557'; 

export const goto = async (path) => {
    history.pushState({}, null, path);
}

export const getEntries = (params, spread=false) => {
	let entries:any = spread ? {} : [];
	for (let entry of params.entries()) {
		if (spread) {
			entries[entry[0]] = entry[1];
		} else {
			entries.push({ [entry[0]]: entry[1] });
		}
    }
    return entries;
}

export const getParam = (key) => {
    let url = window.location;
    let params = new URLSearchParams(url.search);
    return params.getAll(key)
}
export const getAllParams = (spread = false) => {
    let url = window.location;
    let params = new URLSearchParams(url.search);
    return getEntries(params, spread);
}

export const deleteParam = (key, spread = false) => {
	let url = window.location;
	let params = new URLSearchParams(url.search);
	params.delete(key);
	return getEntries(params, spread);
}

type ParamsObject = {
  [key: string]: string|number|Array<any>|object // can be string|number value or array
};
export const deleteParams = (params: ParamsObject, spread = false) => {
	let url = window.location;
	let urlParams = new URLSearchParams(url.search);
	let paramsKeysArray = Object.keys(params);
	for (let key of paramsKeysArray) {
		if (Array.isArray(params[key])) {
			paramValLoop: for (let value of Object.values(params[key])) {
				if (urlParams.get(key) === value) {
					urlParams.delete(key);
					break paramValLoop;
				}
			}
		} else {
			if (params[key]) {
				if (params[key] === urlParams.get(key)) {
					urlParams.delete(key);
				}
			} else {
				urlParams.delete(key);
			}
		}
	}
	return getEntries(urlParams, spread);
}

export const pushParams = (passParams = undefined) => {
	let url = window.location;
	let urlSearch = url.search;
    let params = passParams ? passParams : new URLSearchParams(urlSearch);
	let newParams = params.toString();
	if (urlSearch && !passParams) {
		urlSearch = urlSearch.startsWith('?') ? urlSearch.substring(1) : urlSearch;
		if (urlSearch === newParams) return;
	}
	return history.pushState({}, '', decodeURIComponent(`${window.location.pathname}${newParams ? '?' : ''}${params}`));
}

export const removeURLQuery = (query) => { // will discontinue!!! use deleteParam or URLParams instead
	var url = window.location.href.split('?')[0] + '?';
	var sPageURL = decodeURIComponent(window.location.search.substring(1)),
		sURLVariables = sPageURL.split('&'),
		sParameterName,
		i;

	for (i = 0; i < sURLVariables.length; i++) {
		sParameterName = sURLVariables[i].split('=');
		if (sParameterName[0] != query) {
			url = url + sParameterName[0] + '=' + sParameterName[1] + '&';
		}
	}
	let newURL = url.substring(0, url.length - 1);
	if (window.history) {
		history.pushState({}, null, newURL);
	}
	return newURL;
};

export class URLParams {
	params = new URLSearchParams(window.location.search);

	getParams = () => {
		return this.params = new URLSearchParams(window.location.search);
    };
    
    getParam = (key) => {
        return this.params.get(key);
    }

	set = (key, value) => {
		if (Array.isArray(value) && value.length && typeof value[0] === 'string' && value[0].indexOf(',') > -1) {
			let fixArray0 = value[0].split(',');
			value = value.splice(1);
			value = [...fixArray0, ...value];
		}
		let existing: any = this.params.getAll(key);
		if (Array.isArray(existing) && existing.length == 1) {
			existing = existing[0].split(',');
		}

		// let valueArray = Array.isArray(value) && value.length ? value : [];

		if (typeof value != 'object' && value) {
			this.params.set(key, value);
		} else if (Array.isArray(value) && value.length && value.toString() !== '') {
			value = [...new Set(value)];

			this.params.set(key, value.join(','));
		} else if ((typeof value != 'object' && !value) || (Array.isArray(value) && !value.length)) {
			this.delete(key);
		}
	};

	append = (key, value) => {
		if (typeof value != 'object' && value) {
			this.params.set(key, value);
		} else if (Array.isArray(value) && value.length && value.toString() !== '') {
			this.params.set(key, value.join(','));
		}
	};

	delete = (key) => {
		this.params.delete(key);
    };
    
    deleteAll = () => {
        let keysForDel = [];
        this.params.forEach((value, key) => {
            keysForDel.push(key);
        });

        keysForDel.forEach(key => {
            this.params.delete(key);
        });
        this.push();
    }

	entries = (spread = false) => {
		return getEntries(this.params, spread);
	};

	push = () => {
		let locationSearch = window.location.search;
		let newParams = this.params.toString();
		if (locationSearch) {
			locationSearch = locationSearch.startsWith('?') ? locationSearch.substring(1) : locationSearch;
			if (locationSearch === newParams) return;
		}
		window.history.pushState({}, '', decodeURIComponent(`${window.location.pathname}${newParams ? '?' : ''}${this.params}`));
	};
}