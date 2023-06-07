<svelte:options accessors />

<script lang="ts">
	import { onMount, tick, createEventDispatcher, onDestroy } from 'svelte';
	import { fly } from 'svelte/transition';
	import { beforeUpdate, afterUpdate } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbVL-' + randomN;
	export let items: any = [];
	export let extraLoadOffset: number = 300; // extra pixels for lazyload trigger

	export let className: string = '';
	export let topElementClass: string = '';
	export let bottomElementClass: string = '';

	export let itemClass: string = '';
	export let activeItemClass: string = '';
	export let activeTriggerItemClass: string = 'active';

	// read-only, but visible to consumers via bind:start
	export let start = 0;
	export let end = 0;

	const dispatch = createEventDispatcher();

	// local state
	let itemHeight: number = 0;
	let heightMap: any = [];
	let rows: any;
	let activeRows: any;
	let contents: any;
	let visible: any;
	let mounted: boolean;

	let top = 0;
	let bottom = 0;
	let rfrTmr: NodeJS.Timeout;

	$: viewportHeight = window.innerHeight;

	$: visible = items.slice(start, end).map((data: any, i: number) => {
		return { index: i + start, data };
	});

	$: console.log(visible);

	// whenever `items` changes, invalidate the current heightmap
	$: if (mounted) refresh();

	export async function refreshVirtualList() {
		await refresh();
	}

	const getRows = () => {
		if (itemClass) {
			rows = document.getElementsByClassName(itemClass);
		} else {
			rows = document.getElementsByTagName('svelte-virtual-list-row');
		}
		activeRows = document.getElementsByClassName(activeItemClass);
	};

	const getBottom = () => {
		let b = 0;
		for (let i = end; i < items.length; i++) {
			b += heightMap[i] || itemHeight;
		}
		bottom = b;
	};

	async function refresh() {
		await tick(); // wait until the DOM is up to date
		getRows();

		heightMap.length = items.length;

		let contentHeight = 0; //top - scrollY;
		let i = start;

		while (contentHeight < viewportHeight + extraLoadOffset && i < items.length) {
			const row = rows && rows.length > 0 ? rows[i - start] : undefined;
			if (row) {
				let rowHeight = (heightMap[i - start] = row.offsetHeight);
				if (!itemHeight) itemHeight = rowHeight;
				if (activeRows && activeRows.length > 0 && row.classList.contains(activeTriggerItemClass)) {
					let activeSibling = row.nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						rowHeight += activeSibling.offsetHeight;
					}
				}
				contentHeight += rowHeight;
			}
			i += 1;
		}
		end = i;

		getBottom();

		if (rfrTmr) clearTimeout(rfrTmr);
		rfrTmr = setTimeout(() => {
			dispatch('refresh');
			console.log('object');
		}, 0);
	}

	async function handleScroll() {
		getRows();

		const scrollY = contents ? -contents.getBoundingClientRect().top : 0;

		for (let i = 0; i < rows.length; i++) {
			let rowHeight = rows[i].offsetHeight;
			if (!itemHeight) itemHeight = rowHeight;
			if (activeRows && activeRows.length) {
				if (rows[i] && rows[i].classList.contains(activeTriggerItemClass)) {
					let activeSibling = rows[i].nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						rowHeight += activeSibling.offsetHeight;
					}
				}
			}
			heightMap[start + i] = rowHeight;
		}
		let i = 0;
		let y = 0;
		while (i < items.length) {
			let rowHeight = heightMap[i];
			if (y + rowHeight > scrollY - extraLoadOffset) {
				start = i;
				top = y;
				break;
			}
			y += rowHeight;
			i += 1;
		}

		while (i < items.length) {
			y += heightMap[i];
			i += 1;
			if (y > scrollY + viewportHeight + extraLoadOffset) break;
		}

		end = i;

		getBottom();
	}

	onMount(async () => {
		window.addEventListener('scroll', handleScroll, false);
		mounted = true;
	});

	onDestroy(() => {
		window.removeEventListener('scroll', handleScroll, false);
	});
</script>

{#if items.length > 0}
	<div id={'t-' + id} class={topElementClass} bind:this={contents} style="height:{top}px;" />
	{#each visible as row (row.index)}
		<!-- <span transition:fly={{ y: 500, duration: 500 }}>test</span> -->
		{#if !itemClass}
			<svelte-virtual-list-row class={className}>
				<slot item={row.data} index={row.index}>Missing template</slot>
			</svelte-virtual-list-row>
		{:else}
			<slot item={row.data} index={row.index}>Missing template</slot>
		{/if}
	{/each}
	<div id={'b-' + id} class={bottomElementClass} style="height:{bottom}px;" />
{/if}

<style>
	svelte-virtual-list-row {
		overflow: hidden;
	}
</style>
