<script lang="ts">
	import { Swiper } from 'swiper';
	import { Navigation, Pagination, Scrollbar, Mousewheel } from 'swiper/modules';
	import type { SwiperModule, SwiperOptions } from 'swiper/types';
	import 'swiper/css';
	import 'swiper/css/navigation';
	import 'swiper/css/pagination';
	import 'swiper/css/scrollbar';
	import { onMount, onDestroy } from 'svelte';
	// import type SwiperModule from 'swiper/types/modules';

	let randomN = Math.floor(Math.random() * 10000);

	export let id: string = 'bbDD-' + randomN;
	export let className: string = '';
	export let scrollbarClass: string = '';
	export let navigation: boolean = false;
	export let pagination: boolean = false;
	export let scrollbar: boolean = false;
	export let disabled = false;
	export let config: SwiperOptions = {};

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
		if (!config) {
			config = {};
		}
		// if (disabled) return;
		// Swiper = (await import('swiper')).default;
		// let Navigation = navigation ? (await import('swiper')).Navigation : undefined;
		// let Pagination = pagination ? (await import('swiper')).Pagination : undefined;
		let modules: SwiperModule[] = [];
		if (navigation) {
			modules.push(Navigation);
			if (!config['navigation']) config['navigation'] = {};
			config['navigation']['nextEl'] = `.swiper-button-next.${id}`;
			config['navigation']['prevEl'] = `.swiper-button-prev.${id}`;
		}
		if (pagination) {
			modules.push(Pagination);
			if (!config['pagination']) config['pagination'] = {};
			config['pagination']['el'] = `.swiper-pagination.${id}`;
			config['pagination']['type'] = 'bullets';
			config['pagination']['clickable'] = true;
		}
		if (scrollbar) {
			modules.push(Scrollbar);
			modules.push(Mousewheel);
			if (!config['scrollbar']) config['scrollbar'] = {};
			config['scrollbar']['el'] = `.swiper-scrollbar.${id}`;
			config['scrollbar']['draggable'] = true;
		}
		config['mousewheel'] = { sensitivity: 1, releaseOnEdges: true };

		const swiper = new Swiper(`#${id}`, {
			...config,
			modules: modules
		});
	};
</script>

{#if !disabled}
	<div class="bbSwiperWrap relative {id}">
		{#if navigation}
			<div class="bbSwiper-nav-btn swiper-button-prev {id} justify-end" />
			<div class="bbSwiper-nav-btn swiper-button-next {id} justify-end" />
		{/if}
		<div {id} class="bbSwiper swiper {className}" class:mounted={isMounted}>
			<div class="swiper-wrapper">
				<slot />
				<!-- <div class="swiper-slide">Slide 1</div>
		<div class="swiper-slide">Slide 2</div>
		<div class="swiper-slide">Slide 3</div> -->
			</div>
		</div>
		{#if pagination}
			<div class="bbSwiper-pagination swiper-pagination {id}" />
		{/if}

		{#if scrollbar}
			<div class="swiper-scrollbar {id} {scrollbarClass}" />
		{/if}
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
		z-index: 2;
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
	.bbSwiper-pagination {
		top: 100%;
		z-index: 2;
	}
	:global(.swiper-pagination-bullet-active) {
		background: var(--text-color) !important;
	}
	:global(.swiper-pagination-bullet) {
		width: 6px !important;
		height: 6px !important;
		margin: 3px !important;
	}
</style>
