<script lang="ts">
	import { onMount } from 'svelte';
	export let width: number = 500;
	export let height: number = 100;
	export let className: string = '';

	onMount(() => {
		document.documentElement.style.setProperty('--rainbow-width', `${width}px`);
		document.documentElement.style.setProperty('--rainbow-height', `${height}px`);
	});
</script>

<div class="rainbowLoader {className}" {...$$restProps}>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="rainbow"></div>
	<div class="h"></div>
	<div class="v"></div>
</div>

<style>
	.rainbowLoader {
		width: var(--rainbow-width);
		height: var(--rainbow-height);
		overflow: hidden;
	}
	.rainbow {
		zoom: 0.5;
		height: 100%;
		top: 0;
		position: absolute;
		transform: rotate(10deg);
		transform-origin: top right;
	}
	.rainbow:nth-child(1) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 44.1s linear infinite slide;
		animation-delay: -1.8s;
	}
	.rainbow:nth-child(2) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #e879f9,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 43.2s linear infinite slide;
		animation-delay: -3.6s;
	}
	.rainbow:nth-child(3) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #5eead4,
			0 0 50px 25px #e879f9,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 42.3s linear infinite slide;
		animation-delay: -5.4s;
	}
	.rainbow:nth-child(4) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #5eead4,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 41.4s linear infinite slide;
		animation-delay: -7.2s;
	}
	.rainbow:nth-child(5) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #5eead4,
			0 0 50px 25px #e879f9,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 40.5s linear infinite slide;
		animation-delay: -9s;
	}
	.rainbow:nth-child(6) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 39.6s linear infinite slide;
		animation-delay: -10.8s;
	}
	.rainbow:nth-child(7) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 38.7s linear infinite slide;
		animation-delay: -12.6s;
	}
	.rainbow:nth-child(8) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 37.8s linear infinite slide;
		animation-delay: -14.4s;
	}
	.rainbow:nth-child(9) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 36.9s linear infinite slide;
		animation-delay: -16.2s;
	}
	.rainbow:nth-child(10) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 36s linear infinite slide;
		animation-delay: -18s;
	}
	.rainbow:nth-child(11) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 35.1s linear infinite slide;
		animation-delay: -19.8s;
	}
	.rainbow:nth-child(12) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 34.2s linear infinite slide;
		animation-delay: -21.6s;
	}
	.rainbow:nth-child(13) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 33.3s linear infinite slide;
		animation-delay: -23.4s;
	}
	.rainbow:nth-child(14) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #5eead4,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 32.4s linear infinite slide;
		animation-delay: -25.2s;
	}
	.rainbow:nth-child(15) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 31.5s linear infinite slide;
		animation-delay: -27s;
	}
	.rainbow:nth-child(16) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 30.6s linear infinite slide;
		animation-delay: -28.8s;
	}
	.rainbow:nth-child(17) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 29.7s linear infinite slide;
		animation-delay: -30.6s;
	}
	.rainbow:nth-child(18) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #e879f9,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 28.8s linear infinite slide;
		animation-delay: -32.4s;
	}
	.rainbow:nth-child(19) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 27.9s linear infinite slide;
		animation-delay: -34.2s;
	}
	.rainbow:nth-child(20) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 27s linear infinite slide;
		animation-delay: -36s;
	}
	.rainbow:nth-child(21) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 26.1s linear infinite slide;
		animation-delay: -37.8s;
	}
	.rainbow:nth-child(22) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #5eead4,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 25.2s linear infinite slide;
		animation-delay: -39.6s;
	}
	.rainbow:nth-child(23) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #60a5fa,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #e879f9,
			130px 0 80px 40px white;
		animation: 24.3s linear infinite slide;
		animation-delay: -41.4s;
	}
	.rainbow:nth-child(24) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #60a5fa,
			50px 0 50px 25px #5eead4,
			130px 0 80px 40px white;
		animation: 23.4s linear infinite slide;
		animation-delay: -43.2s;
	}
	.rainbow:nth-child(25) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #e879f9,
			0 0 50px 25px #5eead4,
			50px 0 50px 25px #60a5fa,
			130px 0 80px 40px white;
		animation: 22.5s linear infinite slide;
		animation-delay: -45s;
	}

	@keyframes slide {
		from {
			right: -25vw;
		}
		to {
			right: 125vw;
		}
	}
	.h {
		box-shadow: 0 0 calc(var(--rainbow-height) * 0.7) calc(var(--rainbow-height) * 0.7) white;
		width: 100%;
		height: 0;
		bottom: 0;
		left: 0;
		position: absolute;
	}

	.v {
		box-shadow: 0 0 calc(var(--rainbow-height) * 0.7) calc(var(--rainbow-height) * 0.7) white;
		width: 0;
		height: 100%;
		bottom: 0;
		left: 0;
		position: absolute;
	}
</style>
