import { browser } from '$app/environment';
import { onMount } from 'svelte';
import { writable } from 'svelte/store';

// Create a writable store for the viewport height
const viewportHeight = writable('100vh');
export const viewportContentScroll = writable(0);

export const initViewportHeight = () => {
	if (browser) {
		let appShellMain: HTMLDivElement | null = document.querySelector('#bbAppShellMain');
		const updateHeight = () => {
			let headerHeight = 0;
			let mobileBottomNavigationHeight = 0;
			let header: HTMLDivElement | null = document.querySelector('#bbHeader');
			let mobileBottomNavigation: HTMLDivElement | null = document.querySelector('#bbMobileBottomNavigation.floating');

			if (header) {
				headerHeight = header.offsetHeight;
			}
			if (mobileBottomNavigation) {
				mobileBottomNavigationHeight = mobileBottomNavigation.offsetHeight;
			}
			const vh = window.innerHeight * 0.01;
			const panelContent = document.querySelector('#panel-content');
			const panelContentPadding = panelContent ? (parseInt(getComputedStyle(panelContent).padding) ?? 0) : 0; // number only

			debugger;
			const vhcotent = (window.innerHeight - headerHeight - mobileBottomNavigationHeight - panelContentPadding) * 0.01;
			document.documentElement.style.setProperty('--app-height', `${vh}px`);
			document.documentElement.style.setProperty('--app-content-height', `${vhcotent}px`);
			document.documentElement.style.setProperty('--app-header-height', `${headerHeight}px`);
			document.documentElement.style.setProperty('--app-mobile-bottom-navigation-height', `${mobileBottomNavigationHeight}px`);

			// Get safe area insets
			const safeAreaTop = parseInt(getComputedStyle(document.documentElement).getPropertyValue('--sat') || '0');
			const envSafeAreaTop = parseInt(getComputedStyle(document.documentElement).getPropertyValue('env(safe-area-inset-top)') || '0');
			const safeAreaBottom = parseInt(getComputedStyle(document.documentElement).getPropertyValue('--sab') || '0');
			const envSafeAreaBottom = parseInt(getComputedStyle(document.documentElement).getPropertyValue('env(safe-area-inset-bottom)') || '0');

			// Use the larger value between calculated safe area and env safe area
			const finalSafeArea = Math.max(safeAreaTop, envSafeAreaTop);
			document.documentElement.style.setProperty('--sat', `${finalSafeArea}px`);
			const finalSafeAreaBottom = Math.max(safeAreaBottom, envSafeAreaBottom);
			document.documentElement.style.setProperty('--sab', `${finalSafeAreaBottom}px`);
		};

		// Initial update
		updateHeight();
		setTimeout(() => {
			updateHeight();
		}, 300);

		// Update on resize and orientation change
		window.addEventListener('resize', updateHeight);
		window.addEventListener('orientationchange', () => setTimeout(updateHeight, 100));
		if (appShellMain) {
			appShellMain?.addEventListener('scroll', () => {
				viewportContentScroll.set(appShellMain.scrollTop);
			});
		}
	}
};
export { viewportHeight };

export const verticalCenterAlign = (node: HTMLElement, customElement: string = '') => {
	let cElement = node;
	if (customElement) {
		cElement = document.querySelector('.' + customElement) || (document.querySelector('#' + customElement) as HTMLElement);
	}
	if (!node) return;

	const applyAlignment = () => {
		const windowHeight = window.innerHeight;
		const contentHeight = cElement ? cElement.offsetHeight : node.offsetHeight;
		if (contentHeight < windowHeight) {
			node.classList.add('justify-center');
			node.classList.remove('justify-start');
		} else {
			node.classList.add('justify-start');
			node.classList.remove('justify-center');
		}
	};

	// Run once on mount
	applyAlignment();

	// Throttled resize handler
	let timeoutId: number | null = null;
	let lastRun = 0;
	const waitMs = 150;
	const onResize = () => {
		const now = Date.now();
		const remaining = waitMs - (now - lastRun);
		if (remaining <= 0) {
			lastRun = now;
			applyAlignment();
		} else {
			if (timeoutId !== null) {
				window.clearTimeout(timeoutId);
			}
			timeoutId = window.setTimeout(() => {
				lastRun = Date.now();
				applyAlignment();
				timeoutId = null;
			}, remaining);
		}
	};

	window.addEventListener('resize', onResize);

	return {
		destroy() {
			window.removeEventListener('resize', onResize);
			if (timeoutId !== null) {
				window.clearTimeout(timeoutId);
			}
		}
	};
};
