<!--
    BBA Image
    Developer: Kawsar, 
    Example of use:
        	<Image src="/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->
<script context="module" lang="ts">
	let lastSrcLoaded: string[] = [];
</script>

<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { load } from 'recaptcha-v3';
	import { fade } from 'svelte/transition';

	export let src: string = '',
		alt: string = '',
		className: string = '',
		componentClass: string = '',
		width: string | number = '',
		height: string | number = '',
		maxWidth: string | number = '',
		maxHeight: string | number = ''; // 100%, 100px, 100vw,..

	let isLoading = false,
		loadFailed = false,
		loadDone = false,
		srcSet = '',
		isMounted = false;

	onMount(async () => {
		isMounted = true;
		// loadImage();
	});

	$: if (src) {
		loadImage();
	}

	const loadImage = () => {
		setTimeout(async () => {
			const img = new Image();
			img.src = src;
			isLoading = true;

			img.onload = async () => {
				isLoading = false;
				loadDone = true;
				srcSet = src;
				lastSrcLoaded.push(src);
			};
			img.onerror = () => {
				isLoading = false;
				loadFailed = true;
			};
		}, 0);
		return '';
	};

	const _styleHeight = height ? `height:${height}${typeof height === 'number' ? 'px' : ''};` : '';
	const _styleWidth = width ? `width:${width}${typeof width === 'number' ? 'px' : ''};` : 'width:100%;';
	const _styleMaxWidth = maxWidth ? `max-width:${maxWidth}${typeof maxWidth === 'number' ? 'px' : ''};` : '';
	const _styleMaxHeight = maxHeight ? `max-height:${maxHeight}${typeof maxHeight === 'number' ? 'px' : ''};` : '';
</script>

{#key src}
	{#if isMounted}
		<div
			class="{!loadDone && !lastSrcLoaded.includes(src) ? 'bg-loading' : ''} relative flex items-center justify-center {className}"
			class:disabled={loadFailed}
			class:ni={loadFailed}
			style="{_styleHeight}{_styleWidth}{_styleMaxWidth}{_styleMaxHeight}"
		>
			{#if loadFailed}
				<div class="absolute flex w-full! justify-center self-center">
					<SvgIcon icon="warning-black" size={18} />
				</div>
			{:else if isLoading && !lastSrcLoaded.includes(src)}
				<!-- <div
				class="load_placeholder db"
				style="{height ? `height:${height}${typeof height === 'number' ? 'px' : ''};` : ''} width:50px; height:50px; {maxWidth
					? `max-width:${maxWidth}${typeof maxWidth === 'number' ? 'px' : ''};`
					: ''}{maxHeight ? `max-height:${maxHeight}${typeof maxHeight === 'number' ? 'px' : ''};` : ''}"
			/> -->
			{:else}
				<img
					in:fade={!lastSrcLoaded.includes(src) ? { delay: 0, duration: 250 } : { duration: 1 }}
					src={srcSet}
					{alt}
					class={componentClass}
					class:isLoading
					width={width ? width : undefined}
					height={height ? height : undefined}
					{...$$restProps}
				/>
			{/if}
		</div>
	{/if}
{/key}

<style>
	.isLoading {
		opacity: 0;
	}
	img {
		max-width: 100%;
		max-height: 100%;
	}
</style>
