import { LOCAL_DOMAIN } from './urls';
import { get } from 'svelte/store';

export const Selectors = {
	bbInput: '.bbInput input',
	bbTextArea: '.bbTextArea > textarea',
	bbDD: '.bbDD > .gsContextMenu',
	bbToggle: '.bbToggle',
	bbToggleGroup: '.bbToggleGroup',
	bbToggleButton: '.bbToggleButton',
	bbCB: '.bbCB',
	bbCustomValidator: '.bbCustomValidator',
    bbTicket: '.bbTicket',
    bbTG: '.bbTG'
};

import { writable } from 'svelte/store';

const DeviceMethods = {
	mobile: false,
	tablet: false,
	desktop: false,
	change: false,
};

export const device = writable(DeviceMethods);
export const mobilesearch = writable({
	search: false,
	searchParent: '',
	searchChild: '',
});

export const debounce = (func, time = 100) => {
	let debounceTmr;
	return (event) => {
		if (debounceTmr) clearTimeout(debounceTmr);
		debounceTmr = setTimeout(func, time, event);
	};
};

const checkDevice = () => {
	let _DeviceMethods = get(device);
	if (window.matchMedia('only screen and (max-width: 767px)').matches) {
		if (!_DeviceMethods.mobile) {
			_DeviceMethods.change = true;
		} else {
			_DeviceMethods.change = false;
		}
		_DeviceMethods.mobile = true;
		_DeviceMethods.tablet = false;
		_DeviceMethods.desktop = false;
	} else if (window.matchMedia('only screen and (min-width: 768px) and (max-width: 991px)').matches) {
		if (!_DeviceMethods.tablet) {
			_DeviceMethods.change = true;
		} else {
			_DeviceMethods.change = false;
		}
		_DeviceMethods.tablet = true;
		_DeviceMethods.mobile = false;
		_DeviceMethods.desktop = false;
	} else if (window.matchMedia('(min-width: 992px)').matches) {
		if (!_DeviceMethods.desktop) {
			_DeviceMethods.change = true;
		} else {
			_DeviceMethods.change = false;
		}
		_DeviceMethods.desktop = true;
		_DeviceMethods.mobile = false;
		_DeviceMethods.tablet = false;
	}
	device.update((value) => (value = _DeviceMethods));
};
checkDevice();
if (window) {
	window.addEventListener(
		'resize',
		debounce(() => {
			checkDevice();
		}, 100)
	);
}

export const isProduction: boolean = process.env.PRODUCTION && !location.hostname.startsWith('www.globaltest') && location.hostname != 'localhost' ? true : false; // rollup replaces on compile
const src = process.env.DEVICE === 'mobile' ? './src/assets' : isProduction ? '/ui/public' : location.host.startsWith('localhost') ? 'ui/public' : '/ui/public';
export { src };

export const scrollTo = (top?: number | string, smooth: boolean = true) => {
	let topPos = undefined;
	if (typeof top == 'number') {
		topPos = top;
	} else {
		let topEl: any = document.getElementById('top') || document.getElementsByClassName(top)[0];
		if (!topEl) return;
		topPos = topEl.offsetTop;
	}

	window.scrollTo({
		top: topPos ? topPos : 0,
		left: 0,
		behavior: smooth ? 'smooth' : 'auto',
	});
};

export function arraysEqual(a, b) {
	if (a === b) return true;
	if (a == null || b == null) return false;
	if (a.length !== b.length) return false;

	// If you don't care about the order of the elements inside
	// the array, you should sort both arrays here.
	// Please note that calling sort on an array will modify that array.
	// you might want to clone your array first.
	for (var i = 0; i < a.length; ++i) {
		if (JSON.stringify(a[i]) !== JSON.stringify(b[i])) {
			return false;
		}
	}

	return true;
}

export const removeItemFromArray = (array, item) => {
	return array.filter((f) => f !== item);
};

export const sortArray = (array, value: any, key?) => {
    debugger
    if (value === true) {
        return array.sort();
    } else if (value === false) {
        return array.sort((a, b) => {
            if (a > b) {
                return -1;
            }
            if (a < b)
                return 1;
            return 0;
        });
    } else if (!key) {
        return array.sort(function (x, y) { return x == value ? -1 : y == value ? 1 : 0; });
    } else if (key) {
        return array.sort((a, b) => {
            if (a[key] == value)
                return -1;
            if (a[key] != value)
                return 1;
            return 0;
        });
    }
} 

export const fastCompare = (a, b) => {
		var lookup = {};
		let equals = true;
		for (var j in b) {
			lookup[b[j]] = b[j];
		}

		if (a.length != b.length) return false;

		for (var i in a) {
			if (typeof lookup[a[i]] != 'undefined') {
			} else {
				equals = false;
			}
			break;
		}

		return equals;
	};


interface hcOptions {
	disabled?: boolean;
    setMaxWidth?: boolean;
    delay?: number;
}

export const hoverClass = (node: HTMLElement, options: hcOptions = { disabled: false, setMaxWidth: false, delay: 0 }) => {
    let hcTmr;
    node.onmouseover = (event) => {
		if (options.disabled) return;
		if (event && event.target) {
			let target: any = event.target;
			if (target.classList.contains('hc_ignore') || target.closest('.hc_ignore')) {
				return;
			}
        }
        clearTimeout(hcTmr);
		hcTmr = setTimeout(() => {
			if (options.setMaxWidth) {
				node.style.maxWidth = node.clientWidth + 'px';
				for (let i = 0; i < node.children.length; i++) {
					let el: any = node.children[i];
					el.style.maxWidth = el.clientWidth + 'px';
				}
			}
			node.classList.add('hover');
		},  options.delay ? options.delay : 0);
	};
	node.onmouseleave = () => {
		if (options.disabled) return;
		clearTimeout(hcTmr);
		hcTmr = setTimeout(() => {
			if (options.setMaxWidth) {
				node.style.maxWidth = '';
				for (let i = 0; i < node.children.length; i++) {
					let el: any = node.children[i];
					el.style.maxWidth = '';
				}
			}
			node.classList.remove('hover');
        }, options.delay > 0 ? options.delay/2 : 0);
	};
};

export const removeURLQuery = (query) => {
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
        this.params = new URLSearchParams(window.location.search);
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

	entries = () => {
		let entries = [];
		for (let entry of this.params.entries()) {
			// console.log(entry[0] + ', ' + entry[1]);
			// entries.push(entry[0] + ', ' + paentryir[1])
			// entries[entry[0]] = entry[1]
			entries.push({ [entry[0]]: entry[1] });
		}
		return entries;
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

var loadedSrcs = {};
export const loadScript = async (src, async = true, type = 'text/javascript') => {
	if (loadedSrcs[src]) return;

	return new Promise((resolve, reject) => {
		try {
			loadedSrcs[src] = true;
			const el = document.createElement('script');
			const container = document.head || document.body;

			el.type = type;
			el.async = async;
			el.src = src;

			el.addEventListener('load', () => {
				resolve({ status: true });
			});

			el.addEventListener('error', () => {
				reject({
					status: false,
					message: `Failed to load the script ${src}`,
				});
				loadedSrcs[src] = false;
			});

			container.appendChild(el);
		} catch (err) {
			reject(err);
		}
	});
};

export async function asyncLoadScript(src) {
	if (asyncLoadScript.loading.has(src)) return;
	asyncLoadScript.loading.add(src);
	function load(src) {
		return new Promise(function (resolve, reject) {
			if (asyncLoadScript.loaded.has(src)) {
				resolve(null);
			} else {
				var script = document.createElement('script');
				script.onload = resolve;
				script.src = src;
				document.head.appendChild(script);
			}
		});
	}
	var promises = [];
	promises.push(load(src));
	await Promise.all(promises);
	asyncLoadScript.loaded.add(src);
	asyncLoadScript.loading.delete(src);
}
asyncLoadScript.loaded = new Set();
asyncLoadScript.loading = new Set();

export const generatePDFfromBlob = (blob, name?) => {
	var byteCharacters = atob(blob);
	var byteNumbers = new Array(byteCharacters.length);
	for (var i = 0; i < byteCharacters.length; i++) {
		byteNumbers[i] = byteCharacters.charCodeAt(i);
	}
	var byteArray = new Uint8Array(byteNumbers);
	var file = new Blob([byteArray], { type: 'application/pdf;base64' });
	var fileURL: any = URL.createObjectURL(file);
	let w = window.open(fileURL, '_blank');
	if (typeof w == "object" && name) {
		setTimeout(function () {
			w.document.title = name;
		}, 30);
	}
	return fileURL;
};

export const generateCSVFile = (csvString) => {
	var encodedUri = 'data:text/csv;charset=utf-8,' + encodeURI(csvString);
	window.open(encodedUri, '_blank');
};

export const generateExcelFile = (csvString, fileName?) => {
	let saveAs;
	import('file-saver').then((component) => {
		saveAs = component.default;

		let blob = new Blob([base64toBlob(csvString, 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet')], {});
		saveAs.saveAs(blob, `${fileName ? fileName : 'BBA-generated-excel'}.xlsx`);
	});
	var encodedUri = 'data:application/vnd.ms-excel;base64,' + encodeURI(csvString);
	window.open(encodedUri, '_blank');
};

function base64toBlob(base64Data, contentType) {
	contentType = contentType || '';
	let sliceSize = 1024;
	let byteCharacters = atob(base64Data);
	let bytesLength = byteCharacters.length;
	let slicesCount = Math.ceil(bytesLength / sliceSize);
	let byteArrays = new Array(slicesCount);
	for (let sliceIndex = 0; sliceIndex < slicesCount; ++sliceIndex) {
		let begin = sliceIndex * sliceSize;
		let end = Math.min(begin + sliceSize, bytesLength);

		let bytes = new Array(end - begin);
		for (var offset = begin, i = 0; offset < end; ++i, ++offset) {
			bytes[i] = byteCharacters[offset].charCodeAt(0);
		}
		byteArrays[sliceIndex] = new Uint8Array(bytes);
	}
	return new Blob(byteArrays, { type: contentType });
}

// $$ method checks if syntax is safe (not undefined and undefined of xx)
// with this you can skip optional parameters checks in if statements, example:
// instead of "if (obj && obj.data && obj.data.array)" you call "if ($$(()=>obj.data.array))"
export const isSafe = (syntax: any) => {
    try {
        return syntax();
  } catch (e) {
        return false;
  }
}
