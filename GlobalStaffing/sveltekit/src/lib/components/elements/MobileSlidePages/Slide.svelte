<script lang="ts">
	import { onMount, onDestroy, getContext, afterUpdate } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import pullToRefresh, { pullManage } from '$lib/components/elements/PullToRefresh.svelte';
	import type { Writable } from 'svelte/store';

	export let slideWidthPercent: number;
	export let active: boolean = false;
	export let index: number = -1; // Index of this slide
	export let className: string = '';

	const activeSlideStore = getContext<Writable<number>>('activeSlideIndex');
	let randomID = Math.random().toString(36).substring(2, 15);
	let slideId = `bbPSSlide${randomID + index}`;
	let previouslyActive = false;

	$: if (activeSlideStore) {
		active = index === $activeSlideStore;
	}

	afterUpdate(() => {
		if (!$device.desktop) {
			if (active && !previouslyActive) {
				pullManage(`#bbAppShell`, `#${slideId}`);
				previouslyActive = true;
			} else if (!active && previouslyActive) {
				previouslyActive = false;
			}
		}
	});
</script>

<div id={slideId} data-slide={index + 1} class="bbPSSlide {className}" style="width: {slideWidthPercent}%; flex-shrink: 0;">
	<slot {active}></slot>
</div>

<style>
	.bbPSSlide {
		height: 100%;
		overflow-y: auto;
		-webkit-overflow-scrolling: touch;
		position: relative;
	}
</style>
