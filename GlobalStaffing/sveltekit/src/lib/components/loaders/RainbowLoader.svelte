<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';
	export let width: number | string = 500;
	export let height: number | string = 100;
	export let className: string = '';
	export let opacity: number | undefined = undefined;
	export let kind: 'default' | 'blue' | 'purple' = 'default';

	let container: HTMLDivElement;
	let mounted = false;

	function updateSize() {
		if (!container || !mounted) return;
		const w = typeof width === 'number' ? `${width}px` : width;
		const h = typeof height === 'number' ? `${height}px` : height;
		container.style.width = w;
		container.style.height = h;
	}

	onMount(() => {
		mounted = true;
		updateSize();
	});

	$: if (mounted) {
		width, height;
		updateSize();
	}
</script>

<div bind:this={container} class="rainbowLoader kind-{kind} {className}" class:reduced-motion={$reducedMotionStore} {...$$restProps} style:opacity={opacity || undefined}>
	<div class="rainbowLoader-mask">
		<div class="gradient-bg"></div>
		<div class="magenta-blob"></div>
		<div class="blue-blob"></div>
		<div class="purple-blob"></div>
		<div class="orange-blob"></div>
		<div class="light-blob"></div>
		<div class="deep-blue-blob"></div>
	</div>
</div>

<style>
	.rainbowLoader {
		position: relative;
		overflow: hidden;
		background: transparent;
		display: flex;
		align-items: center;
		justify-content: center;
		opacity: 0.7;
		mask-image: linear-gradient(to bottom, rgba(0, 0, 0, 1) 50%, transparent 100%);
		-webkit-mask-image: linear-gradient(to bottom, rgba(0, 0, 0, 1) 50%, transparent 100%);
		pointer-events: none !important;
		user-select: none !important;
	}

	.rainbowLoader-mask {
		position: relative;
		display: flex;
		align-items: center;
		justify-content: center;
		width: 100%;
		height: 100%;
		mask-image: radial-gradient(ellipse at center, rgba(0, 0, 0, 1) 50%, transparent 100%);
		-webkit-mask-image: radial-gradient(ellipse at center, rgba(0, 0, 0, 1) 50%, transparent 100%);
	}

	.gradient-bg {
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		background: radial-gradient(ellipse at center, rgba(40, 0, 80, 0.4) 0%, rgba(20, 0, 40, 0.2) 70%, transparent 100%);
		filter: blur(10px);
	}

	.magenta-blob {
		position: absolute;
		top: -20%;
		left: -30%;
		width: 100%;
		height: 140%;
		background: radial-gradient(circle at center, rgba(255, 50, 220, 0.9) 0%, rgba(170, 10, 200, 0.6) 40%, transparent 70%);
		mix-blend-mode: screen;
		filter: blur(30px);
		animation: morph1 20s infinite ease-in-out alternate;
	}

	.reduced-motion .magenta-blob {
		animation: none;
	}

	:global(.kind-blue .magenta-blob) {
		background: radial-gradient(circle at center, rgba(64, 50, 255, 0.9) 0%, rgba(10, 145, 223, 0.6) 40%, transparent 70%);
	}

	.blue-blob {
		position: absolute;
		top: -20%;
		right: -30%;
		width: 100%;
		height: 140%;
		background: radial-gradient(circle at center, rgba(90, 120, 255, 0.9) 0%, rgba(60, 80, 220, 0.6) 40%, transparent 70%);
		mix-blend-mode: screen;
		filter: blur(30px);
		animation: morph2 22s infinite ease-in-out alternate;
	}

	.reduced-motion .blue-blob {
		animation: none;
	}

	.purple-blob {
		position: absolute;
		bottom: -30%;
		left: 10%;
		width: 80%;
		height: 120%;
		background: radial-gradient(circle at center, rgba(140, 30, 240, 0.8) 0%, rgba(110, 20, 180, 0.5) 40%, transparent 70%);
		mix-blend-mode: screen;
		filter: blur(35px);
		animation: morph3 24s infinite ease-in-out alternate;
	}

	.reduced-motion .purple-blob {
		animation: none;
	}

	:global(.kind-blue .purple-blob) {
		background: radial-gradient(circle at center, rgba(30, 40, 240, 0.8) 0%, rgba(37, 178, 228, 0.5) 40%, transparent 70%);
	}

	.orange-blob {
		position: absolute;
		top: 40%;
		left: 40%;
		width: 50%;
		height: 50%;
		background: radial-gradient(circle at center, rgba(255, 100, 100, 0.8) 0%, rgba(255, 70, 30, 0.3) 50%, transparent 80%);
		mix-blend-mode: screen;
		filter: blur(25px);
		animation: morph4 18s infinite ease-in-out alternate;
		opacity: 0.6;
	}

	.reduced-motion .orange-blob {
		animation: none;
	}

	:global(.kind-blue .orange-blob) {
		background: radial-gradient(circle at center, rgba(6, 64, 255, 0.8) 0%, rgba(30, 199, 255, 0.3) 0%, transparent 80%);
	}

	.light-blob {
		position: absolute;
		top: 30%;
		left: 20%;
		width: 60%;
		height: 40%;
		background: radial-gradient(circle at center, rgba(255, 255, 255, 0.8) 0%, rgba(200, 180, 255, 0.2) 40%, transparent 70%);
		mix-blend-mode: screen;
		filter: blur(20px);
		animation: morph5 19s infinite ease-in-out alternate;
		opacity: 0.4;
	}

	.reduced-motion .light-blob {
		animation: none;
	}

	.deep-blue-blob {
		position: absolute;
		bottom: 0%;
		right: 10%;
		width: 70%;
		height: 80%;
		background: radial-gradient(circle at center, rgba(0, 50, 180, 0.7) 0%, rgba(20, 0, 100, 0.4) 50%, transparent 80%);
		mix-blend-mode: screen;
		filter: blur(40px);
		animation: morph6 26s infinite ease-in-out alternate;
	}

	.reduced-motion .deep-blue-blob {
		animation: none;
	}

	@keyframes morph1 {
		0% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 60% 40% 70% 30% / 60% 30% 70% 40%;
		}
		33% {
			transform: scale(1.3) translate(20%, 15%) rotate(12deg);
			border-radius: 70% 30% 50% 50% / 30% 70% 40% 60%;
		}
		66% {
			transform: scale(0.85) translate(-25%, 20%) rotate(-15deg);
			border-radius: 40% 60% 30% 70% / 50% 40% 70% 30%;
		}
		100% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 60% 40% 40% 60% / 50% 30% 70% 50%;
		}
	}

	@keyframes morph2 {
		0% {
			transform: scale(0.9) translate(0, 0) rotate(0deg);
			border-radius: 40% 60% 70% 30% / 40% 50% 60% 50%;
		}
		33% {
			transform: scale(1.35) translate(-30%, 10%) rotate(-18deg);
			border-radius: 70% 30% 60% 40% / 30% 70% 60% 40%;
		}
		66% {
			transform: scale(0.8) translate(25%, -20%) rotate(15deg);
			border-radius: 30% 70% 40% 60% / 60% 30% 70% 40%;
		}
		100% {
			transform: scale(0.9) translate(0, 0) rotate(0deg);
			border-radius: 70% 30% 60% 40% / 50% 40% 60% 50%;
		}
	}

	@keyframes morph3 {
		0% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 50% 50% 40% 60% / 40% 60% 50% 50%;
		}
		33% {
			transform: scale(1.4) translate(-25%, -20%) rotate(15deg);
			border-radius: 30% 70% 70% 30% / 60% 40% 30% 70%;
		}
		66% {
			transform: scale(0.75) translate(30%, 25%) rotate(-20deg);
			border-radius: 70% 30% 40% 60% / 40% 60% 70% 30%;
		}
		100% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 30% 70% 50% 50% / 60% 40% 30% 70%;
		}
	}

	@keyframes morph4 {
		0% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 60% 40% 30% 70% / 60% 40% 70% 30%;
		}
		50% {
			transform: scale(1.5) translate(-30%, 25%) rotate(-25deg);
			border-radius: 40% 60% 70% 30% / 30% 70% 40% 60%;
		}
		100% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 70% 30% 40% 60% / 50% 50% 60% 40%;
		}
	}

	@keyframes morph5 {
		0% {
			transform: scale(0.9) translate(0, 0) rotate(0deg);
			border-radius: 30% 70% 50% 50% / 50% 50% 60% 40%;
		}
		50% {
			transform: scale(1.45) translate(35%, -30%) rotate(20deg);
			border-radius: 60% 40% 30% 70% / 40% 60% 70% 30%;
		}
		100% {
			transform: scale(0.9) translate(0, 0) rotate(0deg);
			border-radius: 60% 40% 40% 60% / 70% 30% 50% 50%;
		}
	}

	@keyframes morph6 {
		0% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 50% 50% 60% 40% / 30% 70% 50% 50%;
		}
		33% {
			transform: scale(1.25) translate(-20%, 25%) rotate(-15deg);
			border-radius: 60% 40% 40% 60% / 50% 50% 40% 60%;
		}
		66% {
			transform: scale(0.8) translate(30%, -15%) rotate(22deg);
			border-radius: 40% 60% 70% 30% / 60% 40% 30% 70%;
		}
		100% {
			transform: scale(1) translate(0, 0) rotate(0deg);
			border-radius: 70% 30% 40% 60% / 30% 70% 60% 40%;
		}
	}

	/* Responsive sizing for dots based on container */
	.dot {
		width: min(15%, 60px);
		height: min(15%, 60px);
	}

	@media (max-width: 200px) {
		.dot {
			width: 30px;
			height: 30px;
		}
	}

	@media (max-width: 600px) {
		.magenta-blob,
		.blue-blob,
		.purple-blob,
		.orange-blob,
		.light-blob,
		.deep-blue-blob {
			display: none;
		}
		.magenta-blob {
			display: block;
			filter: blur(12px);
			mix-blend-mode: normal;
			width: 80%;
			height: 80%;
			left: 10%;
			top: 10%;
		}
		.gradient-bg {
			filter: blur(6px);
		}
	}
</style>
