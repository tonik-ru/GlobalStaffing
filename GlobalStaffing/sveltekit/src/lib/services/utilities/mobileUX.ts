/**
 * Prevents the mobile browser behaviour that moves to the next or previous page
 * in your browser's history when you swipe in from the edge of the screen.
 *
 * @returns A function to call to resume the browser's normal behaviour.
 */

// Module-scoped state to allow external teardown
const EDGE_GUTTER_PX = 20;
let blockSwipe = false;
let isActive = false;
let onTouchStartRef: ((ev: TouchEvent) => void) | null = null;
let onTouchMoveRef: ((ev: TouchEvent) => void) | null = null;
let listenerOptionsRef: AddEventListenerOptions | null = null;

export function preventBrowserHistorySwipeGestures() {
	if (typeof window === 'undefined' || typeof document === 'undefined') {
		return () => {};
	}

	const hasTouch = 'ontouchstart' in window || (navigator.maxTouchPoints || 0) > 0;
	if (!hasTouch) {
		return () => {};
	}

	if (isActive) {
		return destroyBrowserHistorySwipeGestures;
	}

	function onTouchStart(ev: TouchEvent) {
		if (ev.touches.length !== 1) {
			blockSwipe = false;
			return;
		}

		const touch = ev.touches[0];
		const x = touch.clientX;
		blockSwipe = x <= EDGE_GUTTER_PX || x >= window.innerWidth - EDGE_GUTTER_PX;

		// Proactively prevent default if within the gutter; some browsers interpret the
		// very first touchstart near the edge as a navigation hint.
		if (blockSwipe && ev.cancelable) {
			ev.preventDefault();
		}
	}

	function onTouchMove(ev: TouchEvent) {
		if (!blockSwipe) {
			return;
		}
		if (ev.touches.length !== 1) {
			blockSwipe = false;
			return;
		}
		if (ev.cancelable) {
			ev.preventDefault();
		}
	}

	// Safari and some mobile browsers may treat touch listeners as passive by default.
	// Use capture to run before page handlers and maximize chances of blocking nav.
	const options: AddEventListenerOptions = { passive: false, capture: true, once: false };

	document.addEventListener('touchstart', onTouchStart, options);
	document.addEventListener('touchmove', onTouchMove, options);

	// Save references for external teardown
	onTouchStartRef = onTouchStart;
	onTouchMoveRef = onTouchMove;
	listenerOptionsRef = options;
	isActive = true;

	return destroyBrowserHistorySwipeGestures;
}

/**
 * Removes the edge-swipe prevention listeners if they are currently active.
 * Safe to call multiple times.
 */
export function destroyBrowserHistorySwipeGestures() {
	if (!isActive || !onTouchStartRef || !onTouchMoveRef || !listenerOptionsRef) {
		return;
	}
	console.log('destroyBrowserHistorySwipeGestures');

	document.removeEventListener('touchstart', onTouchStartRef, listenerOptionsRef);
	document.removeEventListener('touchmove', onTouchMoveRef, listenerOptionsRef);

	onTouchStartRef = null;
	onTouchMoveRef = null;
	listenerOptionsRef = null;
	blockSwipe = false;
	isActive = false;
}
