<script context="module" lang="ts">
	type tRowHeight = { desktop: number; tablet: number; mobile: number };
</script>

<script lang="ts">
	import { viewportSize } from '$lib/services/misc/window-stores/viewport';
	import { onMount, tick, createEventDispatcher, onDestroy } from 'svelte';
	import { device } from '$lib/services/utilities/general';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbVL-' + randomN;
	export let items: any = [];
	export let height: number | string = '500px';
	export let rowHeight: tRowHeight = { desktop: 50, tablet: 50, mobile: 50 };
	export let activeRowHeight: tRowHeight = { desktop: 160, tablet: 160, mobile: 160 };

	export let extraLoadOffset: number = 300; // extra pixels for lazyload trigger

	export let parentElement: any = window;

	export let className: string = '';
	export let topElementClass: string = '';
	export let bottomElementClass: string = '';

	// export let wrapTag = true;
	export let itemClass: string = '';
	export let activeItemClass: string = '';
	export let activeTriggerItemClass: string = 'active';

	// read-only, but visible to consumers via bind:start
	export let start = 0;
	export let end = 0;

	const dispatch = createEventDispatcher();

	// local state
	let height_map: any = [];
	let rows: any;
	let activeRows: any;
	let viewport = window;
	let contents: any;
	// $: viewport_height = window.innerHeight;
	let visible: any;
	let mounted: boolean;

	let top = 0;
	let bottom = 0;
	let average_height: number;

	$: visible = items.slice(start, end).map((data: any, i: number) => {
		return { index: i + start, data };
	});

	$: if (mounted) refresh(items, $viewportSize.height, rowHeight);

	export async function refreshVirtualList() {
		await refresh(items, $viewportSize.height, rowHeight);
	}

	let rfrTmr: NodeJS.Timeout;
	async function refresh(items: any, viewport_height: number, rowHeight: tRowHeight) {
		activeRows = document.getElementsByClassName(activeItemClass);
		const scrollY = viewport.scrollY - (contents ? contents.offsetTop : 0);

		await tick(); // wait until the DOM is up to date
		let content_height = 0; //top - scrollY;
		let i = start;

		let itemHeightDeviceMatch = rowHeight.desktop;
		let activeItemHeightDeviceMatch = activeRowHeight.desktop;

		if (!$device.desktop) {
			itemHeightDeviceMatch = $device.mobile ? rowHeight.mobile : rowHeight.tablet;
			activeItemHeightDeviceMatch = $device.mobile ? activeRowHeight.mobile : activeRowHeight.tablet;
		}

		while (content_height < viewport_height + extraLoadOffset && i < items.length) {
			let row = rows && rows.length ? rows[i - start] : undefined;

			if (!row) {
				end = i + 1;
				await tick(); // render the newly visible row
				row = rows[i - start];
			}

			let row_height = 0;

			if (activeRows && activeRows.length) {
				if (row.classList.contains(activeTriggerItemClass)) {
					let activeSibling = row.nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						// let activeSiblingHeight = activeSibling.offsetHeight;
						row_height += itemHeightDeviceMatch;
						row_height += activeItemHeightDeviceMatch;
					}
				}
			}
			content_height += row_height;
			i += 1;
		}
		// console.log(content_height);
		end = i;

		const remaining = items.length - end;
		average_height = (top + content_height) / end;

		bottom = remaining * average_height;
		height_map.length = items.length;

		clearTimeout(rfrTmr);
		rfrTmr = setTimeout(() => {
			dispatch('refresh');
		}, 0);
	}

	let sTmr: NodeJS.Timeout;
	async function handle_scroll() {
		const scrollY = contents ? -contents.getBoundingClientRect().top : 0;
		const old_start = start;
		// console.log('handlescroll');
		let refresh = false;

		let itemHeightDeviceMatch = rowHeight.desktop;
		let activeItemHeightDeviceMatch = activeRowHeight.desktop;

		if (!$device.desktop) {
			itemHeightDeviceMatch = $device.mobile ? rowHeight.mobile : rowHeight.tablet;
			activeItemHeightDeviceMatch = $device.mobile ? activeRowHeight.mobile : activeRowHeight.tablet;
		}

		for (let v = 0; v < rows.length; v += 1) {
			let rowHeight = itemHeightDeviceMatch;
			if (activeRows && activeRows.length) {
				refresh = true;
				if (rows[v].classList.contains(activeTriggerItemClass)) {
					let activeSibling = rows[v].nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						rowHeight += activeItemHeightDeviceMatch;
					}
				}
			}
			height_map[start + v] = rowHeight;
		}
		let i = 0;
		let y = 0;
		// console.log(active_rows_height);
		while (i < items.length) {
			let row_height = height_map[i] || average_height;
			if (y + row_height > scrollY - extraLoadOffset) {
				start = i;
				top = y;
				break;
			}
			y += row_height;
			i += 1;
		}

		while (i < items.length) {
			y += height_map[i] || average_height;
			i += 1;
			if (y > scrollY + $viewportSize.height + extraLoadOffset) break;
		}

		end = i;

		const remaining = items.length - end;
		average_height = y / end;

		while (i < items.length) {
			height_map[i++] = average_height;
		}
		bottom = remaining * average_height;

		// prevent jumping if we scrolled up into unknown territory
		if (start < old_start) {
			await tick();

			let expected_height = 0;
			let actual_height = 0;

			for (let i = start; i < old_start; i += 1) {
				if (rows[i - start]) {
					expected_height += height_map[i];
					actual_height += itemHeightDeviceMatch;
				}
			}

			const d = actual_height - expected_height;
		}

		if (refresh) {
			refreshVirtualList();
		}

		clearTimeout(sTmr);
		sTmr = setTimeout(() => {
			refreshVirtualList();
		}, 100);
	}

	const getRows = async () => {
		if (!itemClass) {
			rows = document.getElementsByTagName('svelte-virtual-list-row');
		} else {
			let topPad = document.getElementById('t-' + id);
			let bottomPad = document.getElementById('b-' + id);
			if (topPad && bottomPad) {
				rows = document.getElementsByClassName(itemClass);
				activeRows = document.getElementsByClassName(activeItemClass);
			}
		}
	};

	onMount(async () => {
		await getRows();
		if (typeof parentElement == 'string') {
			let parent;
			parent = document.getElementById(parentElement);
			if (!parent) {
				parent = document.querySelector('.' + parentElement);
			}
			if (!parent) return;
			parentElement = parent;
		}
		parentElement.addEventListener('scroll', handle_scroll, false);
		mounted = true;
	});

	onDestroy(() => {
		parent.removeEventListener('scroll', handle_scroll, false);
	});
</script>

{#if items.length > 0}
	<div id={'t-' + id} class={topElementClass} bind:this={contents} style="height:{top}px;" />
	<!-- <svelte-virtual-list-contents bind:this={contents} style="padding-top: {top}px; padding-bottom: {bottom}px;"> -->
	{#each visible as row (row.index)}
		{#if !itemClass}
			<svelte-virtual-list-row class={className}>
				<slot item={row.data} index={row.index}>Missing template</slot>
			</svelte-virtual-list-row>
		{:else}
			<slot item={row.data} index={row.index}>Missing template</slot>
		{/if}
	{/each}
	<div id={'b-' + id} class={bottomElementClass} style="height:{bottom}px;" />
	<!-- </svelte-virtual-list-contents> -->
{/if}

<style>
	svelte-virtual-list-row {
		overflow: hidden;
	}
</style>
