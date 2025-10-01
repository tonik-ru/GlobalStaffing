<script lang="ts">
	import { onMount } from 'svelte';
	import { tweened } from 'svelte/motion';
	import { cubicOut } from 'svelte/easing';
	import { scale } from 'svelte/transition';
	export let size = 150;
	export let delayIn = 200;

	const speed = tweened(6);

	onMount(() => {
		// change --orb-duratio to 30
		setTimeout(() => {
			speed.set(5, { duration: 6000, easing: cubicOut });
			setTimeout(() => {
				speed.set(4, { duration: 6000, easing: cubicOut });
				setTimeout(() => {
					speed.set(3, { duration: 6000, easing: cubicOut });
				}, 400);
			}, 400);
		}, 400);
	});
</script>

<div in:scale|local={{ start: 0.7, duration: 1200, easing: cubicOut, delay: delayIn }} class="orb-container" style="width: {size}px; height: {size}px;">
	<div class="orb-container" style="--orb-size: {size}px; width: {size}px; height: {size}px; --orb-speedmultiplier: {$speed};">
		<div class="orb"></div>
	</div>
</div>

<style>
	@property --angle {
		syntax: '<angle>';
		inherits: false;
		initial-value: 0deg;
	}

	@property --orb-speedmultiplier {
		syntax: '<number>';
		inherits: true;
		initial-value: 10;
	}

	:root {
		--orb-bg: oklch(90.06% 0.0001 271.152 / 0.438);
		--orb-bginner: oklch(90.06% 0.0001 271.152 / 0.742);
		--orb-c1: oklch(51.327% 0.27709 294.686 / 0.219);
		--orb-c2: oklch(59.191% 0.23588 286.947 / 0.5);
		--orb-c3: oklch(67.797% 0.15957 242.987 / 0.4);
		--orb-overlay: overlay;
		--orb-contrast: 2;
		--orb-duration: 3s;
		--orb-speedmultiplier: 10;
		--orb-opacity: 0.7;
	}

	:global([data-theme='dark']) {
		--orb-bg: #1b1b1e70;
		--orb-bginner: #ffffff00;
		--orb-c1: oklch(50.616% 0.27372 295.359 / 0.354);
		--orb-c2: oklch(49.839% 0.22499 284.629 / 0.438);
		--orb-c3: oklch(57.307% 0.20871 265.127 / 0.559);
		--orb-overlay: plus-lighter;
		--orb-contrast: 5;
		--orb-opacity: 1;
	}

	.orb-container {
		display: grid;
		place-items: center;
	}

	.orb {
		display: grid;
		grid-template-areas: 'stack';
		width: 100%;
		height: 100%;
		aspect-ratio: 1;
		overflow: hidden;
		border-radius: 50%;
		/* Make 1em scale with the orb size so blur/shadow match the demo ratios */
		font-size: calc(var(--orb-size, 80vmin) / 80);
	}

	.orb::before,
	.orb::after {
		content: '';
		display: block;
		grid-area: stack;
		width: 100%;
		height: 100%;
		border-radius: 50%;
		transform: translateZ(0);
	}

	.orb::before {
		background:
			conic-gradient(from calc(var(--angle) * 2 * var(--orb-speedmultiplier)) at 25% 70%, var(--orb-c3), transparent 20% 80%, var(--orb-c3)),
			conic-gradient(from calc(var(--angle) * 2 * var(--orb-speedmultiplier)) at 45% 75%, var(--orb-c2), transparent 30% 60%, var(--orb-c2)),
			conic-gradient(from calc(var(--angle) * -3 * var(--orb-speedmultiplier)) at 80% 20%, var(--orb-c1), transparent 40% 60%, var(--orb-c1)),
			conic-gradient(from calc(var(--angle) * 2 * var(--orb-speedmultiplier)) at 15% 5%, var(--orb-c2), transparent 10% 90%, var(--orb-c2)),
			conic-gradient(from calc(var(--angle) * 1 * var(--orb-speedmultiplier)) at 20% 80%, var(--orb-c1), transparent 10% 90%, var(--orb-c1)),
			conic-gradient(from calc(var(--angle) * -2 * var(--orb-speedmultiplier)) at 85% 10%, var(--orb-c3), transparent 20% 80%, var(--orb-c3));
		box-shadow: inset var(--orb-bginner) 0 0 5em 1em;
		filter: blur(3em) contrast(6);
		transition: all 1s ease-in-out;
		animation: rotate 30s linear infinite;
		opacity: var(--orb-opacity) !important;
	}

	.orb::after {
		--dot: 1.5px;
		background-image: radial-gradient(circle at center, var(--orb-bg) var(--dot), transparent var(--dot));
		background-size: calc(var(--dot) * 1.5) calc(var(--dot) * 1.5);
		mask-image: radial-gradient(black 25%, transparent 80%);
		backdrop-filter: blur(1em) contrast(var(--orb-contrast));
		mix-blend-mode: var(--orb-overlay);
	}

	@keyframes rotate {
		to {
			--angle: 360deg;
		}
	}
</style>
