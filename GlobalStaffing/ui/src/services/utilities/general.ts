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
	bbTG: '.bbTG',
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
export const isServerMode: boolean = process.env.SERVERMODE ? true : false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com
const src = process.env.DEVICE === 'mobile' ? './src' : isProduction ? '' : '';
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
	debugger;
	if (value === true) {
		return array.sort();
	} else if (value === false) {
		return array.sort((a, b) => {
			if (a > b) {
				return -1;
			}
			if (a < b) return 1;
			return 0;
		});
	} else if (!key) {
		return array.sort(function (x, y) {
			return x == value ? -1 : y == value ? 1 : 0;
		});
	} else if (key) {
		return array.sort((a, b) => {
			if (a[key] == value) return -1;
			if (a[key] != value) return 1;
			return 0;
		});
	}
};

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

export const hover = (node, config = { enabled: true }) => {
	if (!config.enabled) return;
	let _DeviceMethods = get(device);
	if (_DeviceMethods.desktop) {
		let tmr;
		const nodeMouseOver = (event) => {
			clearTimeout(tmr);
			tmr = setTimeout(() => {
				if (!node.classList.contains('active')) {
					node.dispatchEvent(new CustomEvent('in'));
					node.classList.add('active');
				}
			}, 80);
		};

		const nodeMouseLeave = (event) => {
			clearTimeout(tmr);
			tmr = setTimeout(() => {
				if (node.classList.contains('active')) {
					node.dispatchEvent(new CustomEvent('out'));
					node.classList.remove('active');
				}
			}, 150);
		};

		node.addEventListener('mouseover', nodeMouseOver);
		node.addEventListener('mouseleave', nodeMouseLeave);

		return {
			// update(test) {
			// 	console.log(test);
			// },
			destroy() {
				node.removeEventListener('mouseover', nodeMouseOver);
				node.removeEventListener('mouseleave', nodeMouseLeave);
			},
		};
	} else {
		const nodeCLick = (event) => {
			node.dispatchEvent(new CustomEvent('in'));
			// if (!node.classList.contains('active')) {
			// 	node.classList.add('active');
			// } else {
			// 	node.dispatchEvent(new CustomEvent('out'));
			// 	node.classList.remove('active');
			// }
		};
		node.addEventListener('click', nodeCLick);

		return {
			destroy() {
				node.removeEventListener('click', nodeCLick);
			},
		};
	}
};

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
		hcTmr = setTimeout(
			() => {
				if (options.setMaxWidth) {
					node.style.maxWidth = node.clientWidth + 'px';
					for (let i = 0; i < node.children.length; i++) {
						let el: any = node.children[i];
						el.style.maxWidth = el.clientWidth + 'px';
					}
				}
				node.classList.add('hover');
			},
			options.delay ? options.delay : 0
		);
	};
	node.onmouseleave = () => {
		if (options.disabled) return;
		clearTimeout(hcTmr);
		hcTmr = setTimeout(
			() => {
				if (options.setMaxWidth) {
					node.style.maxWidth = '';
					for (let i = 0; i < node.children.length; i++) {
						let el: any = node.children[i];
						el.style.maxWidth = '';
					}
				}
				node.classList.remove('hover');
			},
			options.delay > 0 ? options.delay / 2 : 0
		);
	};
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
	var fileURL: any = URL.createObjectURL(file);
	let w = window.open(fileURL, '_blank');
	if (typeof w == 'object' && name) {
		setTimeout(function () {
			if (w && w.document) {
				w.document.title = name;
			}
		}, 30);
	}
	return fileURL;
};

export const generateCSVFile = (csvString) => {
	var encodedUri = 'data:text/csv;charset=utf-8,' + encodeURI(csvString);
	window.open(encodedUri, '_self');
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
};

const intersectionObserver = new IntersectionObserver((entries) => entries.forEach((entry) => entry.target.dispatchEvent(new CustomEvent('intersect', { detail: entry }))));

const mutationObserver = new MutationObserver((mutations) =>
	mutations.forEach((m) => {
		m.addedNodes.forEach((node) => {
			if (node instanceof HTMLElement && node.dataset.intersect != null && node.dataset.intersectInitialized == null) {
				intersectionObserver.observe(node);
				node.dataset.intersectInitialized = 'true';
			}
		});
		m.removedNodes.forEach((node) => {
			if (node instanceof HTMLElement) {
				intersectionObserver.unobserve(node);
			}
		});
	})
);

export const runInViewObserver = () => {
	// any <div> we set with data-intersect, it will be bind to intersection observer method.
	let elements = document.querySelectorAll('[data-intersect]')[Symbol.iterator]();
	[...elements].forEach((node: HTMLElement) => {
		intersectionObserver.observe(node);
		node.dataset.intersectInitialized = 'true';
	});

	mutationObserver.observe(document.body, { childList: true, subtree: true });
	/*
	Example of use:
	let visible = false;

	<div data-intersect on:intersect={(e) => (visible = e.detail.isIntersecting)}>
		{#if visible}
			<slot /> or component here
		{/if}
	</div>
	*/
};

export const runA11yKeyup = (e, fn: Function, funcParam?: any) => {
	if (e.key == 'Enter') {
		return fn(funcParam || funcParam == 0 ? funcParam : null);
	}
};
