<script lang="ts">
	import { Swiper, type SwiperOptions, Navigation, Pagination, Scrollbar, Mousewheel } from 'swiper';
	import 'swiper/css';
	import 'swiper/css/navigation';
	import 'swiper/css/pagination';
	import 'swiper/css/scrollbar';
	import { onMount, onDestroy } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);

	export let id: string = 'bbDD-' + randomN;
	export let className: string = '';
	export let scrollbarClass: string = '';
	export let navigation: boolean = false;
	export let pagination: boolean = false;
	export let scrollbar: boolean = false;
	export let disabled = false;
	export let config: SwiperOptions = undefined;

	// let Swiper;
	let isMounted = false;
	onMount(async () => {
		await mountSwiper();
		isMounted = true;
	});

	onDestroy(() => {
		if (Swiper) {
			// Swiper.destroy();
		}
	});

	const mountSwiper = async () => {
		// if (disabled) return;
		// Swiper = (await import('swiper')).default;
		// let Navigation = navigation ? (await import('swiper')).Navigation : undefined;
		// let Pagination = pagination ? (await import('swiper')).Pagination : undefined;
		let modules = [];
		if (navigation) {
			modules.push(Navigation);
			if (!config['navigation']) config['navigation'] = {};
			config['navigation']['nextEl'] = '.swiper-button-next';
			config['navigation']['prevEl'] = '.swiper-button-prev';
		}
		if (pagination) {
			modules.push(Pagination);
		}
		if (scrollbar) {
			modules.push(Scrollbar);
			modules.push(Mousewheel);
			if (!config['scrollbar']) config['scrollbar'] = {};
			config['scrollbar']['el'] = '.swiper-scrollbar';
			config['scrollbar']['draggable'] = true;
		}
		config['mousewheel'] = { sensitivity: 3 };

		const swiper = new Swiper(`#${id}`, {
			...config,
			modules: modules,
		});
	};
</script>

{#if !disabled}
	<div class="bbSwiperWrap p-r">
		{#if navigation}
			<div class="bbSwiper-nav-btn swiper-button-prev jc-e" />
			<div class="bbSwiper-nav-btn swiper-button-next jc-e" />
		{/if}
		<div {id} class="bbSwiper swiper {className}" class:mounted={isMounted}>
			<div class="swiper-wrapper">
				<slot />
				<!-- <div class="swiper-slide">Slide 1</div>
		<div class="swiper-slide">Slide 2</div>
		<div class="swiper-slide">Slide 3</div> -->
			</div>

			{#if pagination}
				<div class="swiper-pagination" />
			{/if}

			{#if scrollbar}
				<div class="swiper-scrollbar {scrollbarClass}" />
			{/if}
		</div>
	</div>
{:else}
	<slot />
{/if}

<style>
	.swiper {
		visibility: hidden;
	}
	.swiper.mounted {
		visibility: visible;
	}
	.bbSwiper-nav-btn {
		position: relative;
		width: 22px;
		height: 22px;
		left: auto !important;
		right: auto !important;
		float: right;
		padding: 0 !important;
		top: -5px !important;
		clear: left;
	}
	.swiper-button-prev {
		float: right;
		margin-right: 25px;
		clear: both;
	}
	.bbSwiper-nav-btn::after {
		font-size: 18px !important;
		line-height: 18px !important;
		color: var(--text-color);
	}
</style>
