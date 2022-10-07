<!--
    BBA Image
    Developer: Kawsar, Nate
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
		maxHeight: string = ''; // 100%, 100px, 100vw,..

	let isLoading = false;

	const onload = (el) => {
		isLoading = true;
		el.addEventListener('load', () => {
			isLoading = false;
		});
		el.addEventListener('error', () => {
			isLoading = false;
		});
	};
</script>

<div class="{isLoading ? 'bg-lightgrey' : ''} p-r d-flex ai-c jc-c {className}" style="{maxWidth ? `max-width:${maxWidth};` : ''}{maxHeight ? `max-height:${maxHeight};` : ''}">
	{#if isLoading}
		<div class="d-flex w-100 jc-c align-self-center p-a">
			<SvgIcon icon="/nopack/animated-fixed-loader" size="md" />
		</div>
	{/if}
	<img use:onload {src} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
</div>

<style>
	.isLoading {
		opacity: 0;
	}
	img {
		max-width: 100%;
		max-height: 100%;
	}
</style>
