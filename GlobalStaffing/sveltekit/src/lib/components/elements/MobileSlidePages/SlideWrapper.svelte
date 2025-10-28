<script lang="ts">
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { quintOut } from 'svelte/easing';
	import { tweened } from 'svelte/motion';
	import { setContext } from 'svelte';
	import { writable } from 'svelte/store';
	import { Validate } from '$services/utilities/validate';

	export let activeSlide: number = 0;
	export let numSlides: number = 1;
	export let deadZone: number = 50;
	export let directionLockThreshold: number = 20;
	export let transitionDuration: number = 300;
	export let slideWidthPercent: number = 100;
	export let validate: boolean = false;
	export let id: string = `bbPSCont-${Math.random().toString(36).substring(2, 15)}`;
	export let className: string = '';

	const dispatch = createEventDispatcher();

	// Create a writable store for active slide
	const activeSlideStore = writable(activeSlide);
	setContext('activeSlideIndex', activeSlideStore);

	let wrapperEl: HTMLDivElement | null = null;
	let swipeStartX = 0;
	let swipeCurrentX = 0;
	let isDragging = false;
	let isSwiping = false;
	let touchStartTime = 0;
	let isAnimating = false;
	let animationTimeoutId: ReturnType<typeof setTimeout> | null = null;

	let gestureDirection: 'horizontal' | 'vertical' | 'undetermined' = 'undetermined';
	let swipeStartY = 0;
	let swipeCurrentY = 0;

	const currentOffsetPercent = tweened(0, {
		duration: transitionDuration,
		easing: quintOut
	});

	$: {
		if (numSlides > 1 && wrapperEl) {
			const targetPercent = activeSlide * (100 / numSlides);
			currentOffsetPercent.set(targetPercent);
		}
		// Update store when activeSlide changes
		$activeSlideStore = activeSlide;
	}

	onMount(() => {
		if (numSlides > 1) {
			const initialPercent = activeSlide * (100 / numSlides);
			currentOffsetPercent.set(initialPercent, { duration: 0 });
		}
	});

	onDestroy(() => {
		if (animationTimeoutId !== null) clearTimeout(animationTimeoutId);
	});

	function animateToSlide(slideIndex: number, duration = transitionDuration) {
		if (slideIndex < 0 || slideIndex >= numSlides) return;

		let valid = Validate(id, false);
		if (!valid && slideIndex > activeSlide) {
			return;
		}

		isAnimating = true;

		activeSlide = slideIndex;
		dispatch('change', { activeSlide });

		const targetPercent = slideIndex * (100 / numSlides);
		currentOffsetPercent
			.set(targetPercent, { duration })
			.then(() => {
				isAnimating = false;
			})
			.catch((err) => {
				isAnimating = false;
				console.error('Animation error:', err);
			});
	}

	function handleTouchStart(e: TouchEvent) {
		if (numSlides <= 1) return;

		swipeStartX = e.touches[0].clientX;
		swipeStartY = e.touches[0].clientY;
		swipeCurrentX = swipeStartX;
		swipeCurrentY = swipeStartY;
		isDragging = true;
		touchStartTime = Date.now();
		gestureDirection = 'undetermined';
		if (wrapperEl) {
			wrapperEl.style.willChange = 'transform';
		}
	}

	async function handleTouchMove(e: TouchEvent) {
		if (!isDragging) return;
		const touch = e.touches[0];
		swipeCurrentX = touch.clientX;
		swipeCurrentY = touch.clientY;

		const deltaX = swipeCurrentX - swipeStartX;
		const deltaY = swipeCurrentY - swipeStartY;
		const absDeltaX = Math.abs(deltaX);
		const absDeltaY = Math.abs(deltaY);

		if (gestureDirection === 'undetermined') {
			if (absDeltaX > directionLockThreshold || absDeltaY > directionLockThreshold) {
				gestureDirection = absDeltaX > absDeltaY ? 'horizontal' : 'vertical';
				if (gestureDirection === 'vertical') {
					isDragging = false;
					if (wrapperEl) {
						wrapperEl.style.willChange = 'auto';
					}
					console.log('118');
					return;
				}
			} else {
				return;
			}
		} else if (gestureDirection === 'vertical') {
			console.log('125');
			return;
		}

		e.preventDefault();
		isSwiping = true;

		// Hard-stop at edges: block dragging beyond first/last slide
		if ((activeSlide === 0 && deltaX > 0) || (activeSlide === numSlides - 1 && deltaX < 0)) {
			const snapPercent = activeSlide * (100 / numSlides);
			currentOffsetPercent.set(snapPercent, { duration: 0 });
			console.log('136');
			return;
		}

		const screenWidth = window.innerWidth;
		const initialPosition = activeSlide * (100 / numSlides);

		const movePercent = (deltaX / screenWidth) * 100;
		const scaledMovePercent = movePercent * (1 / numSlides);
		const newPercent = initialPosition - scaledMovePercent;

		const maxOffsetPercent = 100 - 100 / numSlides;
		let targetPercent = newPercent;

		if (targetPercent < 0) {
			const overflow = -targetPercent;
			targetPercent = -Math.pow(overflow, 0.7);
		} else if (targetPercent > maxOffsetPercent) {
			// Change to a hard clamp if you want exact symmetry with first slide:
			// targetPercent = maxOffsetPercent;
			const overflow = targetPercent - maxOffsetPercent;
			targetPercent = maxOffsetPercent + Math.pow(overflow, 0.7);
		}

		if (isSwiping && gestureDirection === 'horizontal') {
			let valid = true;
			if (validate && targetPercent > 10 && deltaX < 0) {
				valid = Validate(id, false);
				if (!valid) {
					// cancel swipe
					resetSwipeState();
				}
			}
		}

		currentOffsetPercent.set(targetPercent, { duration: 0 });
	}

	function resetSwipeState() {
		isDragging = false;
		isSwiping = false;
		gestureDirection = 'undetermined';
		if (wrapperEl) {
			wrapperEl.style.willChange = 'auto';
		}
	}

	function handleTouchEnd(e: TouchEvent) {
		if (!isDragging) {
			return;
		}

		const wasHorizontalSwipe = gestureDirection === 'horizontal';
		const wasSwiping = isSwiping;
		resetSwipeState();

		if (!wasHorizontalSwipe || !wasSwiping) {
			return;
		}

		const touchEndTime = Date.now();
		const touchDuration = touchEndTime - touchStartTime;
		const deltaX = swipeCurrentX - swipeStartX;
		const absDeltaX = Math.abs(deltaX);
		const velocity = absDeltaX / touchDuration;

		let targetSlide = activeSlide;
		const threshold = window.innerWidth * 0.3;

		if (absDeltaX > threshold || velocity > 0.3) {
			if (deltaX < 0 && activeSlide < numSlides - 1) {
				targetSlide = activeSlide + 1;
			} else if (deltaX > 0 && activeSlide > 0) {
				targetSlide = activeSlide - 1;
			}
		}

		let dynamicDuration = transitionDuration - velocity * 150;
		dynamicDuration = Math.max(150, Math.min(dynamicDuration, transitionDuration));

		if (isAnimating) {
			isAnimating = false;
		}

		setTimeout(() => {
			animateToSlide(targetSlide, dynamicDuration);
		}, 10);
	}

	function handleTouchCancel() {
		if (!isDragging) return;
		resetSwipeState();

		const currentPosition = $currentOffsetPercent;
		const targetPosition = activeSlide * (100 / numSlides);

		if (Math.abs(currentPosition - targetPosition) > 0.5) {
			if (isAnimating) {
				isAnimating = false;
			}

			setTimeout(() => {
				animateToSlide(activeSlide);
			}, 10);
		}
	}

	$: wrapperStyle = `transform: translateX(-${$currentOffsetPercent}%); width: ${numSlides * 100}%;`;
	$: wrapperClass = `slide-wrapper ${$$props.class || ''}`;
</script>

<div
	{id}
	class="bbPSCont slide-container {className}"
	class:swiping={isSwiping}
	data-slides={numSlides}
	data-active-slide={activeSlide + 1}
	on:touchstart={handleTouchStart}
	on:touchmove={handleTouchMove}
	on:touchend={handleTouchEnd}
	on:touchcancel={handleTouchCancel}
>
	<div bind:this={wrapperEl} class={wrapperClass} style={wrapperStyle}>
		<slot {activeSlide} {isSwiping} {isDragging}></slot>
	</div>
</div>

<style>
	.slide-container {
		overflow: hidden;
		width: 100%;
		height: 100%;
		position: relative;
		contain: layout paint;
	}

	.slide-wrapper {
		display: flex;
		height: 100%;
		/* No transition needed here, tweened store handles it */
		position: relative;
	}

	:global(.slide-container .bbPSSlide) {
		overflow: hidden;
		position: relative;
	}

	:global(.slide-container.swiping .bbPSSlide) {
		overflow: visible !important;
	}
</style>
