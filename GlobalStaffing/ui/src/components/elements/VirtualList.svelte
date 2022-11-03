<script lang="ts">
	import { viewportSize } from 'svelte-window-stores/viewport';
	import { onMount, tick, createEventDispatcher, onDestroy } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbVL-' + randomN;
	export let items = [];
	export let height = '500px';
	export let itemHeight = undefined;
	export let extraLoadOffset = 300; // extra pixels for lazyload trigger

	export let parentElement: any = window;

	export let className = '';
	export let topElementClass = '';
	export let bottomElementClass = '';

	// export let wrapTag = true;
	export let itemClass = '';
	export let activeItemClass = '';
	export let activeTriggerItemClass = 'active';

	// read-only, but visible to consumers via bind:start
	export let start = 0;
	export let end = 0;

	const dispatch = createEventDispatcher();

	// local state
	let height_map = [];
	let rows;
	let activeRows;
	let viewport = window;
	let contents;
	// $: viewport_height = window.innerHeight;
	let visible;
	let mounted;

	let top = 0;
	let bottom = 0;
	let average_height;

	$: visible = items.slice(start, end).map((data, i) => {
		return { index: i + start, data };
	});

	// whenever `items` changes, invalidate the current heightmap
	$: if (mounted) refresh(items, $viewportSize.height, itemHeight);

	export async function refreshVirtualList() {
		await refresh(items, $viewportSize.height, itemHeight);
	}

	// case of calling refreshVirtualList from outside:
	/*
    script>>
    let vlBind = [];
	const handleVLRefresh = (index) => {
		vlBind[1].refreshVirtualList();
	};

    and put bind:this={vlBind[1]} on <VirtualList component
    */

	let rfrTmr;
	async function refresh(items, viewport_height, itemHeight) {
		activeRows = document.getElementsByClassName(activeItemClass);
		const scrollY = viewport.scrollY - contents.offsetTop;

		await tick(); // wait until the DOM is up to date
		let content_height = 0; //top - scrollY;
		let i = start;

		let active_rows_height = 0;
		while (content_height < viewport_height + extraLoadOffset && i < items.length) {
			let row = rows && rows.length ? rows[i - start] : undefined;

			if (!row) {
				end = i + 1;
				await tick(); // render the newly visible row
				row = rows[i - start];
			}

			let row_height = (height_map[i] = itemHeight || row ? row.offsetHeight : 0);

			if (activeRows && activeRows.length) {
				if (row.classList.contains(activeTriggerItemClass)) {
					let activeSibling = row.nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						let activeSiblingHeight = activeSibling.offsetHeight;
						row_height += activeSiblingHeight;
						active_rows_height += activeSiblingHeight;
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

	let sTmr;
	async function handle_scroll() {
		const scrollY = -contents.getBoundingClientRect().top;
		const old_start = start;
		console.log('handlescroll');
		let refresh = false;

		let active_rows_height = 0;
		for (let v = 0; v < rows.length; v += 1) {
			let rowHeight = rows[v].offsetHeight;
			if (activeRows && activeRows.length) {
				refresh = true;
				if (rows[v].classList.contains(activeTriggerItemClass)) {
					let activeSibling = rows[v].nextElementSibling;
					if (activeSibling && activeSibling.classList.contains(activeItemClass)) {
						let activeSiblingHeight = activeSibling.offsetHeight;
						rowHeight += activeSiblingHeight;
						active_rows_height += activeSiblingHeight;
					}
				}
			}
			height_map[start + v] = itemHeight || rowHeight;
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
					actual_height += itemHeight || rows[i - start].offsetHeight;
				}
			}

			const d = actual_height - expected_height;
			// viewport.scrollTo(0, scrollY + d);
		}

		if (refresh) {
			refreshVirtualList();
		}

		clearTimeout(sTmr);
		sTmr = setTimeout(() => {
			refreshVirtualList();
		}, 100);

		// TODO if we overestimated the space these
		// rows would occupy we may need to add some
		// more. maybe we can just call handle_scroll again?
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

<!-- <span on:click={refreshVirtualList} style="position:fixed; top:0; left:0; background:green; z-index:100">CLICK TO REFRESH</span> -->

<!-- <svelte:window bind:innerHeight={viewport_height} on:scroll={handle_scroll} /> -->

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

<svelte:options accessors />

<style>
	/* svelte-virtual-list-viewport {
		position: relative;
		overflow-y: auto;
		-webkit-overflow-scrolling: touch;
		display: block;
	} */

	svelte-virtual-list-row {
		overflow: hidden;
	}
</style>
