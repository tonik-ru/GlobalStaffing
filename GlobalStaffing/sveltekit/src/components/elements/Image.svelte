<!--
    BBA Image
    Developer: Kawsar, Nate
    Example of use:
        	<Image src="/contentTheme/1/altStyle-1.jpg" height="200px" width="400px" alt="image alt"/>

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
		maxHeight: string = ''; // 100%, 100px, 100vw,..

	let isLoading = false,
		loadFailed = false,
		loadDone = false,
		srcSet = '',
		isMounted = false;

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
</script>

{#if isMounted}
	<div
		class="{!loadDone ? 'bg-lightgrey bg-loading' : ''} p-r d-flex ai-c jc-c {className}"
		class:disabled={loadFailed}
		class:ni={loadFailed}
		style="{maxWidth ? `max-width:${maxWidth};` : ''}{maxHeight ? `max-height:${maxHeight};` : ''}"
	>
		{#if loadFailed}
			<div class="d-flex w-100 jc-c align-self-center p-a">
				<SvgIcon icon="warning-black" size={18} />
			</div>
		{:else}
			<img src={srcSet} {alt} class={componentClass} class:isLoading width={width ? width : undefined} height={height ? height : undefined} {...$$restProps} />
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
</style>
