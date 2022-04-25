import { LOCAL_DOMAIN } from './urls';
import { get } from 'svelte/store';

export const Selectors = {
	bbInput: '.bbInput > input',
	bbTextArea: '.bbTextArea > textarea',
	bbDD: '.bbDD > .gsContextMenu',
	bbToggle: '.bbToggle',
	bbToggleGroup: '.bbToggleGroup',
	bbToggleButton: '.bbToggleButton',
	bbCB: '.bbCB',
    bbCustomValidator: '.bbCustomValidator',
    bbTicket: '.bbTicket'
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

export const isProduction: boolean = process.env.PRODUCTION ? true : false; // rollup replaces on compile
const src = process.env.DEVICE === 'mobile' ? './src/assets' : isProduction ? '/ui/public' : location.host.startsWith('localhost') ? '' : '/ui/public';
export { src };

export const scrollTo = (top?, smooth:boolean = true) => {
	window.scrollTo({
		top: top ? top : 0,
		left: 0,
		behavior: smooth ? 'smooth' : 'auto'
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

let hcTmr;
interface hcOptions { disabled?: boolean, setMaxWidth?: boolean }
export const hoverClass = (node: HTMLElement, options: hcOptions = { disabled: false, setMaxWidth: false }) => {
    node.onmouseover = (event) => {
        if (options.disabled) return;
        if (event && event.target) {
            let target:any = event.target;
            if (target.classList.contains("hc_ignore") || target.closest(".hc_ignore")) {
                return;
            }
        }
        hcTmr = setTimeout(() => {
            if (options.setMaxWidth) {
                node.style.maxWidth = node.clientWidth + "px";
                for (let i = 0; i < node.children.length; i++) {
                    let el :any = node.children[i]
                    el.style.maxWidth = el.clientWidth + "px";
                }
            }
            node.classList.add('hover');
		}, 0);
	};
    node.onmouseleave = () => {
        if (options.disabled) return;   
		clearTimeout(hcTmr);
        hcTmr = setTimeout(() => {
            if (options.setMaxWidth) {
                node.style.maxWidth = "";
                for (let i = 0; i < node.children.length; i++) {
                    let el :any = node.children[i]
                    el.style.maxWidth = ""
                }
            }
			node.classList.remove('hover');
		}, 0);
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
    var fileURL:any = URL.createObjectURL(file);
    let w = window.open(fileURL, '_blank');
    if (name) {
        setTimeout(function() {
            w.document.title = name;
        }, 30);
    }
    return fileURL;
}