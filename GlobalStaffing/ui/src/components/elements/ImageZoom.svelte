<!--
    BBA Image
    Developer: Nate
    Example of use:
        	<Image src="/assets/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

-->
<script lang="ts">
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

	const onload = (el) => {
		isLoading = true;
		el.addEventListener('load', () => {
			isLoading = false;
		});
		el.addEventListener('error', () => {
			isLoading = false;
			loadFailed = true;
		});
	};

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

<div
	class="{isLoading ? 'bg-lightgrey' : ''} p-r d-flex ai-c jc-c {className}"
	class:disabled={loadFailed}
	class:ni={loadFailed}
	style="{maxWidth ? `width:${maxWidth};max-width:${maxWidth};` : ''}{maxHeight ? `height:${maxHeight};max-height:${maxHeight};` : ''}"
	use:hover>
	{#if isLoading || loadFailed}
		<div class="d-flex w-100 jc-c align-self-center p-a">
			<SvgIcon icon={isLoading ? '/nopack/animated-fixed-loader' : 'warning-black'} size={loadFailed ? 18 : 24} />
		</div>
	{/if}

	<img use:onload {src} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
	{#if zoomHover && hovering}
		<div class="bg-white b-1 ss b-r bbImg_zoom d-flex ai-c ac-c">
			<img {src} {alt} class=" b-r" />
		</div>
	{/if}
</div>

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
