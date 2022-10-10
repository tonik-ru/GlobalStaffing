<!--
    BBA Image
    Developer: Nate
    Example of use:
        	<Image src="/assets/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->
<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon } from '../../services/elements';

	export let src: string = '',
		alt: string = '',
		className: string = '',
		componentClass: string = '',
		width: string | number = '',
		height: string | number = '',
		maxWidth: string | number = '',
		maxHeight: string = '', // 100%, 100px, 100vw,..
		zoomHover: boolean = false;

	let isLoading = false;
	let loadFailed = false;
	let loadDone = false;

	let srcSet;
	let isMounted = false;
	onMount(async () => {
		isMounted = true;
		setTimeout(async () => {
			const img = new Image();
			img.src = src;
			isLoading = true;

			img.onload = async () => {
				setTimeout(async () => {
					isLoading = false;
					loadDone = true;
					srcSet = src;
				}, 0);
			};
			img.onerror = () => {
				isLoading = false;
				loadFailed = true;
			};
		}, 0);
	});

	let hovering = false;
	const hover = (node) => {
		if (zoomHover) {
			node.onmouseover = () => {
				hovering = true;
				console.log('over');
			};
			node.onmouseout = () => {
				hovering = false;
				console.log('out');
			};
		} else {
			return undefined;
		}
	};
</script>

{#if isMounted}
	<div
		class="{!loadDone ? 'bg-lightgrey bg-loading' : ''} p-r d-flex ai-c jc-c {className}"
		class:disabled={loadFailed}
		class:ni={loadFailed}
		style="{maxWidth ? `width:${maxWidth};max-width:${maxWidth};` : ''}{maxHeight ? `height:${maxHeight};max-height:${maxHeight};` : ''}"
		use:hover>
		{#if loadFailed}
			<div class="d-flex w-100 jc-c align-self-center p-a">
				<SvgIcon icon="warning-black" size={18} />
			</div>
		{:else}
			<img src={srcSet} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
			{#if zoomHover && hovering}
				<div class="bg-white b-1 ss b-r bbImg_zoom d-flex ai-c ac-c">
					<img {src} {alt} class=" b-r" />
				</div>
			{/if}
		{/if}
	</div>
{/if}

<style>
	.isLoading {
		opacity: 0;
	}
	img {
		max-width: 100%;
		max-height: 100%;
	}

	.bbImg_zoom {
		position: fixed;
		top: 0;
		left: 0;
		z-index: 1000;
		max-width: 70vw;
		max-height: 80vh;
	}
	.bbImg_zoom img {
		max-height: inherit;
		max-width: inherit;
	}
</style>
