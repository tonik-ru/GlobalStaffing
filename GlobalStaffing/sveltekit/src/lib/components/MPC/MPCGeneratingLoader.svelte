<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { fly, fade } from 'svelte/transition';
	export let floating = false;
	export let type: 'signing' | 'generating' = 'generating';

	// let operationInProgress = true;

	// const handleBeforeUnload = (e) => {
	//     if (operationInProgress) {
	//         e.preventDefault();
	//         e.returnValue = 'There is an operation still in progress. Are you sure you want to leave?';
	//     }
	// };
	// onMount(() => {
	//     window.addEventListener('beforeunload', handleBeforeUnload);
	// });

	// onDestroy(() => {
	//     window.removeEventListener('beforeunload', handleBeforeUnload);
	// });
</script>

<div transition:fade={{ duration: 100 }} class="mpcgenloader d-flex ai-c jc-c flex-column gap-1 p-r ns" class:floating class:bg-blur={floating}>
	<div transition:fly={{ y: 100, duration: 500 }} class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 overflow-hidden" class:shadow-ticket={floating}>
		<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur b-r z3 p-4">
			<CubeLoader />
			<h6 class="mt-2 mb-0">
				{#if type === 'signing'}
					Signing Transaction
				{:else}
					Creating Your Wallet
				{/if}
			</h6>
			<span class="t-6 fs80 lh-sm text-center">This may take a minute.<br />Do not close the browser.</span>
		</div>
		<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} />
	</div>
</div>

<style>
	:global(.mpcgenloader.floating) {
		position: fixed !important;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		z-index: 10 !important;
		padding: 0 !important;
		margin: 0 !important;
	}

	:global(.mpcgenloader.floating:before) {
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
		content: '';
		opacity: 0.1;
		background: linear-gradient(10deg, #f79533, #003cff, #00bbff, #a166ab, #5073b8, #5100ff, #07b39b, #6fba82);

		animation: animatedgradient 5s ease alternate infinite;
		-webkit-animation: animatedgradient 3.5s ease alternate infinite;
		background-size: 300% 300%;
	}
</style>
