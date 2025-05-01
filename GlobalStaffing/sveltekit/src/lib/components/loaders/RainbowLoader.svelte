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
	<div class="rainbow"></div>
	<div class="h"></div>
	<div class="v"></div>
</div>

<style>
	.rainbowLoader {
		width: var(--rainbow-width);
		height: var(--rainbow-height);
		overflow: hidden;
		mask: linear-gradient(to bottom, black 60%, transparent 100%);
		-webkit-mask: linear-gradient(to bottom, black 60%, transparent 100%);
	}
	.rainbow {
		zoom: 0.5;
		height: 95%;
		top: 0;
		position: absolute;
		transform: rotate(10deg);
		transform-origin: top right;
	}
	.rainbow:nth-child(1) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #cc83fd,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 110.25s linear infinite slide;
		animation-delay: -1.8s;
	}
	.rainbow:nth-child(2) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8b6eff,
			130px 0 80px 40px white;
		animation: 108s linear infinite slide;
		animation-delay: -3.6s;
	}
	.rainbow:nth-child(3) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #4f9fee,
			50px 0 50px 25px #a17bff,
			130px 0 80px 40px white;
		animation: 105.75s linear infinite slide;
		animation-delay: -5.4s;
	}
	.rainbow:nth-child(4) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1575ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #a274ff,
			130px 0 80px 40px white;
		animation: 103.5s linear infinite slide;
		animation-delay: -7.2s;
	}
	.rainbow:nth-child(5) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #96cafe,
			50px 0 50px 25px #d283ff,
			130px 0 80px 40px white;
		animation: 101.25s linear infinite slide;
		animation-delay: -9s;
	}
	.rainbow:nth-child(6) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8d70ff,
			130px 0 80px 40px white;
		animation: 99s linear infinite slide;
		animation-delay: -10.8s;
	}
	.rainbow:nth-child(7) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #55a3f0,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 96.75s linear infinite slide;
		animation-delay: -12.6s;
	}
	.rainbow:nth-child(8) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1575ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #9c73ff,
			130px 0 80px 40px white;
		animation: 94.5s linear infinite slide;
		animation-delay: -14.4s;
	}
	.rainbow:nth-child(9) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #63abf2,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 92.25s linear infinite slide;
		animation-delay: -16.2s;
	}
	.rainbow:nth-child(10) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8f72ff,
			130px 0 80px 40px white;
		animation: 90s linear infinite slide;
		animation-delay: -18s;
	}
	.rainbow:nth-child(11) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 87.75s linear infinite slide;
		animation-delay: -19.8s;
	}
	.rainbow:nth-child(12) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8b6eff,
			130px 0 80px 40px white;
		animation: 85.5s linear infinite slide;
		animation-delay: -21.6s;
	}
	.rainbow:nth-child(13) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #4f9fee,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 83.25s linear infinite slide;
		animation-delay: -23.4s;
	}
	.rainbow:nth-child(14) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1575ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #a274ff,
			130px 0 80px 40px white;
		animation: 81s linear infinite slide;
		animation-delay: -25.2s;
	}
	.rainbow:nth-child(15) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #69aff3,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 78.75s linear infinite slide;
		animation-delay: -27s;
	}
	.rainbow:nth-child(16) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8d70ff,
			130px 0 80px 40px white;
		animation: 76.5s linear infinite slide;
		animation-delay: -28.8s;
	}
	.rainbow:nth-child(17) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #55a3f0,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 74.25s linear infinite slide;
		animation-delay: -30.6s;
	}
	.rainbow:nth-child(18) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1575ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #9c73ff,
			130px 0 80px 40px white;
		animation: 72s linear infinite slide;
		animation-delay: -32.4s;
	}
	.rainbow:nth-child(19) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #63abf2,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 69.75s linear infinite slide;
		animation-delay: -34.2s;
	}
	.rainbow:nth-child(20) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8f72ff,
			130px 0 80px 40px white;
		animation: 67.5s linear infinite slide;
		animation-delay: -36s;
	}
	.rainbow:nth-child(21) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #4f9fee,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 65.25s linear infinite slide;
		animation-delay: -37.8s;
	}
	.rainbow:nth-child(22) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1575ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #a274ff,
			130px 0 80px 40px white;
		animation: 63s linear infinite slide;
		animation-delay: -39.6s;
	}
	.rainbow:nth-child(23) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #69aff3,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 60.75s linear infinite slide;
		animation-delay: -41.4s;
	}
	.rainbow:nth-child(24) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #1a85ff,
			0 0 50px 25px #5da7f1,
			50px 0 50px 25px #8f72ff,
			130px 0 80px 40px white;
		animation: 58.5s linear infinite slide;
		animation-delay: -43.2s;
	}
	.rainbow:nth-child(25) {
		box-shadow:
			-130px 0 80px 40px white,
			-50px 0 50px 25px #177fff,
			0 0 50px 25px #4f9fee,
			50px 0 50px 25px #976eff,
			130px 0 80px 40px white;
		animation: 56.25s linear infinite slide;
		animation-delay: -45s;
	}

	@keyframes slide {
		from {
			right: -25vw;
			opacity: 1;
		}
		to {
			right: 150vw;
			opacity: 0;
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
