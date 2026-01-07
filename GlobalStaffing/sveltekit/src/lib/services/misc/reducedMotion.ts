import { writable } from 'svelte/store';

function getInitialValue(): boolean {
	if (typeof document === 'undefined') return false;
	
	const cookieValue = '; ' + document.cookie;
	const parts = cookieValue.split('; reducedMotion=');
	if (parts.length === 2) {
		return parts.pop()?.split(';').shift() === '1';
	}
	
	try {
		const lsValue = localStorage.getItem('__cookie__reducedMotion');
		if (lsValue) {
			const parsed = JSON.parse(lsValue);
			if (parsed && parsed.expire >= Date.now()) {
				return parsed.value === '1';
			}
		}
	} catch {}
	
	return false;
}

export const reducedMotionStore = writable(getInitialValue());

