import { get } from 'svelte/store';
import { writable } from 'svelte/store';
import { ModalCreate } from '$lib/components/modals/modalHandler';
import UAParser, { type IResult } from 'ua-parser-js';

export const Selectors = {
	bbInput: '.bbInput input',
	bbTextArea: '.bbTextArea > textarea',
	bbDD: '.bbDD > .bbDropDown',
	bbMS: '.bbMS > .bbDropDown',
	bbToggle: '.bbToggle',
	bbToggleGroup: '.bbToggleGroup',
	bbToggleButton: '.bbToggleButton',
	bbToggleSwitch: '.bbToggleSwitch',
	bbCB: '.bbCB',
	bbCustomValidator: '.bbCustomValidator',
	bbTicket: '.bbTicket',
	bbTG: '.bbTG',
	bbClip: '.bbClip',
	bbProgress: '.bbProgress',
	bbDaterange: '.bbDaterange'
};

export const genericClickableElements = {
	bbInput: 'bbInput',
	bbTextArea: 'bbTextArea',
	bbToggle: 'bbToggle',
	bbToggleSwitch: 'bbToggleSwitch',
	bbTicket: 'bbTicket',
	bbButton: 'btn',
	bbCheckbox: 'bbCB',
	bbClip: 'bbClip',
	bbContext: 'bbContext',
	bbDaterange: 'bbDaterange'
};

export const protectGenericClickableElements = (node: Event) => {
	if (!node) return true;
	let t: HTMLElement = node.target as HTMLElement;
	if (!t) return true;
	for (let i in genericClickableElements) {
		if (t.classList.contains(genericClickableElements[i]) || t.closest(`.${genericClickableElements[i]}`)) return false;
	}
	return true;
};

const WINDOW: Window = globalThis.window;
const DOCUMENT: Document = globalThis.document;
const HTMLTAG: HTMLElement = DOCUMENT?.documentElement;

class DeviceMethods {
	mobile = false;
	desktop = false;
	change = false;
	deviceSize = 'xs' as 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl';
	deviceSizeID = 0 as 0 | 1 | 2 | 3 | 4 | 5;
	width = 0;
	widthDebounced = 0;
	height = 0;
	pwa_standalone = false;
	UAParse = {} as IResult;
	darkMode = false;
	browserSupport = {
		biometrics: false,
		touch: false
	};
}

export const device = writable(new DeviceMethods());

export const debounce = (func: any, time = 100) => {
	let debounceTmr: NodeJS.Timeout;
	return (event: any) => {
		if (debounceTmr) clearTimeout(debounceTmr);
		debounceTmr = setTimeout(func, time, event);
	};
};

let widthDebouncedTMR: NodeJS.Timeout;
export const checkDevice = (resize = false) => {
	if (typeof WINDOW !== 'undefined') {
		const _DeviceMethods = get(device);
		_DeviceMethods.width = WINDOW.innerWidth;
		_DeviceMethods.height = WINDOW.innerHeight;

		if (HTMLTAG.getAttribute('data-theme') === 'dark') {
			_DeviceMethods.darkMode = true;
		} else {
			_DeviceMethods.darkMode = false;
		}

		if (WINDOW.innerWidth < 576) {
			_DeviceMethods.deviceSize = 'xs';
			_DeviceMethods.deviceSizeID = 0;
		} else if (WINDOW.innerWidth >= 576 && WINDOW.innerWidth < 768) {
			_DeviceMethods.deviceSize = 'sm';
			_DeviceMethods.deviceSizeID = 1;
		} else if (WINDOW.innerWidth >= 768 && WINDOW.innerWidth < 992) {
			_DeviceMethods.deviceSize = 'md';
			_DeviceMethods.deviceSizeID = 2;
		} else if (WINDOW.innerWidth >= 992 && WINDOW.innerWidth < 1200) {
			_DeviceMethods.deviceSize = 'lg';
			_DeviceMethods.deviceSizeID = 3;
		} else if (WINDOW.innerWidth >= 1200 && WINDOW.innerWidth < 1400) {
			_DeviceMethods.deviceSize = 'xl';
			_DeviceMethods.deviceSizeID = 4;
		} else if (WINDOW.innerWidth >= 1400) {
			_DeviceMethods.deviceSize = 'xxl';
			_DeviceMethods.deviceSizeID = 5;
		}

		if (WINDOW.matchMedia('only screen and (max-width: 767px)').matches || _DeviceMethods?.UAParse?.device?.type?.toLowerCase() === 'mobile') {
			if (!_DeviceMethods.mobile) {
				_DeviceMethods.change = true;
			} else {
				_DeviceMethods.change = false;
			}
			_DeviceMethods.mobile = true;
			// _DeviceMethods.tablet = true;
			_DeviceMethods.desktop = false;
		} else if (WINDOW.matchMedia('only screen and (min-width: 768px) and (max-width: 992px)').matches) {
			// if (!_DeviceMethods.tablet) {
			// 	_DeviceMethods.change = true;
			// } else {
			// 	_DeviceMethods.change = false;
			// }
			if (!_DeviceMethods.mobile) {
				_DeviceMethods.change = true;
			} else {
				_DeviceMethods.change = false;
			}
			// _DeviceMethods.tablet = true;
			_DeviceMethods.mobile = true;
			_DeviceMethods.desktop = false;
		} else if (WINDOW.matchMedia('(min-width: 992px)').matches) {
			if (!_DeviceMethods.desktop) {
				_DeviceMethods.change = true;
			} else {
				_DeviceMethods.change = false;
			}
			_DeviceMethods.desktop = true;
			_DeviceMethods.mobile = false;
			// _DeviceMethods.tablet = false;
		}

		if (
			window.matchMedia('(display-mode: standalone)').matches ||
			window.matchMedia('(display-mode: fullscreen)').matches ||
			(typeof window.navigator !== 'undefined' && (window.navigator as any).standalone === true)
		) {
			_DeviceMethods.pwa_standalone = true;
		} else if (isProduction) {
			_DeviceMethods.pwa_standalone = false;
		}

		if (!resize) {
			const uaParser = new UAParser();
			_DeviceMethods.UAParse = uaParser.getResult();
			_DeviceMethods.browserSupport.biometrics = typeof window !== 'undefined' && window.PublicKeyCredential ? true : false;
			_DeviceMethods.browserSupport.touch = 'ontouchstart' in window || navigator.maxTouchPoints > 0;
		}

		if (widthDebouncedTMR) clearTimeout(widthDebouncedTMR);
		widthDebouncedTMR = setTimeout(() => {
			const _DeviceMethods = get(device);
			_DeviceMethods.widthDebounced = WINDOW.innerWidth;
			device.update((value) => (value = _DeviceMethods));
		}, 100);

		device.update((value) => (value = _DeviceMethods));
	}
};
checkDevice();
if (typeof WINDOW !== 'undefined') {
	WINDOW.addEventListener(
		'resize',
		debounce(() => {
			checkDevice(true);
		}, 1)
	);
}

export const isProduction: boolean = process.env.PRODUCTION ? true : false; // rollup replaces on compile
export const isStaging: boolean = process.env.STAGING ? true : false;
export const isServerMode: boolean = process.env.SERVERMODE ? true : false; // used to handle differnt API endpoints // localhost:44339 or globaltest.com
export const src = isProduction ? '' : '';
export const assets = isProduction ? '/assets' : '/src/assets';
export const contentTheme = isProduction ? '/ContentTheme' : '/src/assets/ContentTheme';

// Improved TypeScript type definitions
type ScrollToConfig = {
	offset?: number;
	smooth?: boolean;
};

// Optimized and fixed scrollTo function
export const jumpTo = (target: number | string | HTMLElement, config: ScrollToConfig = {}) => {
	const { offset = 0, smooth = true } = config;
	let targetPosition = 0;
	if (typeof target === 'number') {
		targetPosition = target;
	} else if (typeof target === 'object' && target !== null) {
		// Assuming the target element's position is relative to the viewport
		targetPosition = target.getBoundingClientRect().top + WINDOW.pageYOffset;
	} else if (typeof target === 'string') {
		const targetElement: HTMLElement = (document.getElementById(target) as HTMLElement) || (document.getElementsByClassName(target)[0] as HTMLElement);
		if (targetElement) {
			// OffsetTop is relative to the offsetParent, adding pageYOffset for absolute position from the top
			targetPosition = targetElement.offsetTop + WINDOW.pageYOffset;
		}
	}
	// Use the global window object to scroll, checking if it's defined for SSR/Universal JavaScript environments
	const bbAppShellMain = document.getElementById('bbAppShellMain');
	if (bbAppShellMain && bbAppShellMain.classList.contains('allowScroll')) {
		bbAppShellMain.scrollTo({
			top: targetPosition + offset,
			left: 0,
			behavior: smooth ? 'smooth' : 'auto'
		});
	} else if (typeof WINDOW !== 'undefined') {
		WINDOW.scrollTo({
			top: targetPosition + offset,
			left: 0,
			behavior: smooth ? 'smooth' : 'auto'
		});
	}
};

export function arraysEqual(a: string | any[] | null, b: string | any[] | null) {
	if (a === b) return true;
	if (a == null || b == null) return false;
	if (a.length !== b.length) return false;

	// If you don't care about the order of the elements inside
	// the array, you should sort both arrays here.
	// Please note that calling sort on an array will modify that array.
	// you might want to clone your array first.
	for (let i = 0; i < a.length; ++i) {
		if (JSON.stringify(a[i]) !== JSON.stringify(b[i])) {
			return false;
		}
	}

	return true;
}

export const removeItemFromArray = (array: any[], item: any) => {
	return array.filter((f) => f !== item);
};

export const sortArray = (array: any[], value: any, key?: string | number) => {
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

export const fastCompare = (a: any, b: any) => {
	const lookup: any = {};
	let equals = true;
	for (const j in b) {
		lookup[b[j]] = b[j];
	}

	if (a.length != b.length) return false;

	for (const i in a) {
		if (typeof lookup[a[i]] == 'undefined') {
			equals = false;
		}
		break;
	}

	return equals;
};

interface HoverElementOptions {
	disabled?: boolean;
	setMaxWidth?: boolean;
	delay?: number;
	enabled?: boolean;
}

export const hoverElement = (node: any, options: HoverElementOptions = { disabled: false, setMaxWidth: false, delay: 0, enabled: true }) => {
	if (!options.enabled) return;
	const _DeviceMethods = get(device);

	if (_DeviceMethods.desktop) {
		let tmr: NodeJS.Timeout | undefined;

		const nodeMouseOver = (event: any) => {
			if (options.disabled) return;
			if (event?.target?.classList.contains('hc_ignore') || event?.target?.closest('.hc_ignore')) {
				return;
			}

			if (options.setMaxWidth) {
				node.style.maxWidth = node.clientWidth + 'px';
				for (let i = 0; i < node.children.length; i++) {
					const el: any = node.children[i];
					el.style.maxWidth = el.clientWidth + 'px';
				}
			}
			node.dispatchEvent(new CustomEvent('in'));
			node.classList.add('active', 'hover');
		};

		const nodeMouseLeave = () => {
			if (options.disabled) return;
			if (options.setMaxWidth) {
				node.style.maxWidth = '';
				for (let i = 0; i < node.children.length; i++) {
					const el: any = node.children[i];
					el.style.maxWidth = '';
				}
			}
			node.dispatchEvent(new CustomEvent('out'));
			node.classList.remove('active', 'hover');
		};

		node.addEventListener('mouseover', nodeMouseOver);
		node.addEventListener('mouseleave', nodeMouseLeave);

		return {
			destroy() {
				node.removeEventListener('mouseover', nodeMouseOver);
				node.removeEventListener('mouseleave', nodeMouseLeave);
			}
		};
	} else {
		// Mobile/tablet behavior
		const nodeClick = (event: any) => {
			node.dispatchEvent(new CustomEvent('in'));
		};
		node.addEventListener('click', nodeClick);

		return {
			destroy() {
				node.removeEventListener('click', nodeClick);
			}
		};
	}
};

interface hcOptions {
	disabled?: boolean;
	setMaxWidth?: boolean;
	delay?: number;
}

interface hoverOptions {
	enabled: boolean;
	ignoreElements?: string[];
	delayIn?: number;
	delayOut?: number;
}

export const hover = (node: any, config: hoverOptions = { enabled: true, ignoreElements: [] as string[], delayIn: 80, delayOut: 250 }) => {
	if (!config.enabled) return;
	const _DeviceMethods = get(device);
	if (_DeviceMethods.desktop) {
		let tmr: string | number | NodeJS.Timeout | undefined;
		const nodeMouseOver = (event: any) => {
			clearTimeout(tmr);
			tmr = setTimeout(
				() => {
					if (!node.classList.contains('active')) {
						node.dispatchEvent(new CustomEvent('in'));
						node.classList.add('active');
					}
				},
				config.delayIn !== undefined ? config.delayIn : 80
			);
		};

		const nodeMouseLeave = (event: any) => {
			clearTimeout(tmr);
			tmr = setTimeout(
				() => {
					const t = event.toElement;
					if (t) {
						if (!config.ignoreElements) {
							config.ignoreElements = [];
						}
						for (let i = 0; i < config.ignoreElements.length; i++) {
							const el = config.ignoreElements[i];
							if (t.closest('.' + el) || t.classList.contains(el) || t.closest('#' + el)) {
								return;
							}
						}
					}
					if (node.classList.contains('active')) {
						node.dispatchEvent(new CustomEvent('out'));
						node.classList.remove('active');
					}
				},
				config.delayOut !== undefined ? config.delayOut : 250
			);
		};

		node.addEventListener('mouseover', nodeMouseOver);
		node.addEventListener('mouseleave', nodeMouseLeave);

		return {
			destroy() {
				node.removeEventListener('mouseover', nodeMouseOver);
				node.removeEventListener('mouseleave', nodeMouseLeave);
			}
		};
	} else {
		const nodeCLick = (event: any) => {
			node.dispatchEvent(new CustomEvent('in'));
		};
		node.addEventListener('click', nodeCLick);

		return {
			destroy() {
				node.removeEventListener('click', nodeCLick);
			}
		};
	}
};

export const hoverClass = (node: any, options: hcOptions = { disabled: false, setMaxWidth: false, delay: 0 }) => {
	let hcTmr: string | number | NodeJS.Timeout | undefined;
	node.onmouseover = (event) => {
		if (options.disabled) return;
		if (event && event.target) {
			const target: any = event.target;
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
						const el: any = node.children[i];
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
						const el: any = node.children[i];
						el.style.maxWidth = '';
					}
				}
				node.classList.remove('hover');
			},
			options && options.delay && options.delay > 0 ? options.delay / 2 : 0
		);
	};
};

export const focusOnMount = (node: HTMLElement, selectAll = false) => {
	setTimeout(() => {
		node.focus();
		if (node instanceof HTMLInputElement && selectAll) {
			node.select();
		}
	}, 50);
};

const loadedSrcs: any = {};
export const loadScript = async (src: string, async = true, type = 'text/javascript') => {
	if (loadedSrcs[src]) return;

	return new Promise((resolve, reject) => {
		try {
			loadedSrcs[src] = true;
			const el = DOCUMENT.createElement('script');
			const container = DOCUMENT.head || DOCUMENT.body;

			el.type = type;
			el.async = async;
			el.src = src;

			el.addEventListener('load', () => {
				resolve({ status: true });
			});

			el.addEventListener('error', () => {
				reject({
					status: false,
					message: `Failed to load the script ${src}`
				});
				loadedSrcs[src] = false;
			});

			container.appendChild(el);
		} catch (err) {
			reject(err);
		}
	});
};

export async function asyncLoadScript(src: string) {
	if (asyncLoadScript.loading.has(src)) return;
	asyncLoadScript.loading.add(src);
	function load(src: string) {
		return new Promise(function (resolve) {
			if (asyncLoadScript.loaded.has(src)) {
				resolve(null);
			} else {
				const script = DOCUMENT.createElement('script');
				script.onload = resolve;
				script.src = src;
				DOCUMENT.head.appendChild(script);
			}
		});
	}
	const promises: Promise<unknown>[] = [];
	promises.push(load(src));
	await Promise.all(promises);
	asyncLoadScript.loaded.add(src);
	asyncLoadScript.loading.delete(src);
}
asyncLoadScript.loaded = new Set();
asyncLoadScript.loading = new Set();

export const generatePDFfromBlob = (blob: string, name?: string) => {
	const byteCharacters = atob(blob);
	const byteNumbers = new Array(byteCharacters.length);
	for (let i = 0; i < byteCharacters.length; i++) {
		byteNumbers[i] = byteCharacters.charCodeAt(i);
	}
	const byteArray = new Uint8Array(byteNumbers);
	const file = new Blob([byteArray], { type: 'application/pdf;base64' });
	const fileURL: any = URL.createObjectURL(file);
	if (typeof window !== 'undefined') {
		const w = WINDOW.open(fileURL, '_blank');
		if (typeof w == 'object' && name) {
			setTimeout(function () {
				if (w && w.document) {
					w.document.title = name;
				}
			}, 30);
		}
	}
	return fileURL;
};

export const generateCSVFile = (csvString: string, filename: string = 'export') => {
	// Create a blob from the CSV string
	const blob = new Blob([csvString], { type: 'text/csv;charset=utf-8;' });
	// Generate a URL for the blob
	const url = URL.createObjectURL(blob);

	// Create a temporary anchor element and trigger a download
	const a = document.createElement('a');
	a.href = url;
	a.download = `${filename}.csv`; // Specify the filename for the download
	document.body.appendChild(a); // Append the anchor to the body
	a.click(); // Programmatically click the anchor to trigger the download
	document.body.removeChild(a); // Clean up by removing the anchor from the body

	// Release the created Blob URL
	URL.revokeObjectURL(url);
};

export const generateExcelFile = (csvString: string, fileName?: string) => {
	let saveAs;
	import('file-saver').then((component) => {
		saveAs = component.default;

		const b64blob = base64toBlob(csvString, 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet');
		if (b64blob !== undefined) {
			const blob = new Blob([b64blob], {});
			saveAs.saveAs(blob, `${fileName ? fileName : 'BBA-generated-excel'}.xlsx`);
		}
	});
	const encodedUri = 'data:application/vnd.ms-excel;base64,' + encodeURI(csvString);
	if (typeof WINDOW !== 'undefined') {
		WINDOW.open(encodedUri, '_blank');
	}
};

export function generateAndDownloadTXT(filename: string, text: string, bbk?) {
	const blob = new Blob([text], { type: 'text/plain' });
	const url = URL.createObjectURL(blob);
	const a = document.createElement('a');
	a.style.display = 'none';
	a.href = url;
	a.download = `${filename}${bbk ? '.bbk' : '.txt'}`;
	document.body.appendChild(a);
	a.click();
	document.body.removeChild(a);
	URL.revokeObjectURL(url);
}

function base64toBlob(base64Data: string, contentType: string) {
	contentType = contentType || '';
	const sliceSize = 1024;
	let blobi: Blob | undefined = undefined;
	try {
		const byteCharacters = atob(base64Data);
		const bytesLength = byteCharacters.length;
		const slicesCount = Math.ceil(bytesLength / sliceSize);
		const byteArrays = new Array(slicesCount);
		for (let sliceIndex = 0; sliceIndex < slicesCount; ++sliceIndex) {
			const begin = sliceIndex * sliceSize;
			const end = Math.min(begin + sliceSize, bytesLength);

			const bytes = new Array(end - begin);
			for (let offset = begin, i = 0; offset < end; ++i, ++offset) {
				bytes[i] = byteCharacters[offset].charCodeAt(0);
			}
			byteArrays[sliceIndex] = new Uint8Array(bytes);
		}
		blobi = new Blob(byteArrays, { type: contentType });
	} catch (e) {
		console.log(e);
	}
	return blobi;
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

const intersectionObserver =
	typeof IntersectionObserver !== 'undefined'
		? new IntersectionObserver((entries) => entries.forEach((entry) => entry.target.dispatchEvent(new CustomEvent('intersect', { detail: entry }))))
		: undefined;

const mutationObserver =
	typeof MutationObserver !== 'undefined'
		? new MutationObserver((mutations) =>
				mutations.forEach((m) => {
					m.addedNodes.forEach((node) => {
						if (typeof intersectionObserver !== 'undefined' && node instanceof HTMLElement && node.dataset.intersect != null && node.dataset.intersectInitialized == null) {
							intersectionObserver.observe(node);
							node.dataset.intersectInitialized = 'true';
						}
					});
					m.removedNodes.forEach((node) => {
						if (typeof intersectionObserver !== 'undefined' && node instanceof HTMLElement) {
							intersectionObserver.unobserve(node);
						}
					});
				})
			)
		: undefined;

export const runInViewObserver = () => {
	if (typeof intersectionObserver === 'undefined') return;
	// any <div> we set with data-intersect, it will be bind to intersection observer method.
	const elements = DOCUMENT.querySelectorAll('[data-intersect]')[Symbol.iterator]();
	[...elements].forEach((node: any) => {
		intersectionObserver.observe(node);
		node.dataset.intersectInitialized = 'true';
	});

	if (mutationObserver) {
		mutationObserver.observe(DOCUMENT.body, { childList: true, subtree: true });
	}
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

export const runA11yKeyup = (e: any, fn: any, funcParam?: any) => {
	if (e.key == 'Enter') {
		return fn(funcParam || funcParam == 0 ? funcParam : null);
	}
};

export const windowOpen = (url: string, target?: '_blank' | '_new' | 'iframe', tabName?: string) => {
	if (target === 'iframe') {
		const modal = new ModalCreate();
		modal.modalKind = 'iframe';
		modal.modalIframeConfig = {
			url: url
		};
		modal.modalOpen = true;
		modal.modalOnClose = async () => {
			alert(1);
		};
		modal.create();
	} else {
		if (!WINDOW) return;
		const w = WINDOW.open(url, target ?? '_blank');
		if (typeof w == 'object' && tabName) {
			setTimeout(function () {
				if (w && w.document) {
					w.document.title = tabName;
				}
			}, 30);
		}
	}
};

export function sleep(ms) {
	return new Promise((resolve) => setTimeout(resolve, ms));
}
