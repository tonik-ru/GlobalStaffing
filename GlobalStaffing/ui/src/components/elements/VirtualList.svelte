<svelte:options accessors />

<script lang="ts">
	import { onMount, tick } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbVL-' + randomN;
	export let items = [];
	export let height = '500px';
	export let itemHeight = undefined;
	export const extraLoadOffset = 50; // extra pixels for lazyload trigger

	export let className = '';
	export let topElementClass;
	export let bottomElementClass;

	export let wrapTag = true;

	let foo;

	// read-only, but visible to consumers via bind:start
	export let start = 0;
	export let end = 0;

	// local state
	let height_map = [];
	let rows;
	let viewport = window;
	let contents;
	$: viewport_height = window.innerHeight;
	let visible;
	let mounted;

	let top = 0;
	let bottom = 0;
	let average_height;

	$: visible = items.slice(start, end).map((data, i) => {
		return { index: i + start, data };
	});

	// whenever `items` changes, invalidate the current heightmap
	$: if (mounted) refresh(items, viewport_height, itemHeight);

	export const refreshVirtualList = async () => {
		await refresh(items, viewport_height, itemHeight);
	};

	async function refresh(items, viewport_height, itemHeight) {
		// if (wrapTag) {
		// 	rows = document.getElementsByTagName('svelte-virtual-list-row');
		// } else {
		// 	rows = document.getElementsByClassName('ffff');
		// }

		const scrollY = viewport.scrollY - contents.offsetTop + extraLoadOffset;

		await tick(); // wait until the DOM is up to date

		let content_height = top - scrollY;
		let i = start;

		while (content_height < viewport_height && i < items.length) {
			let row = rows[i - start];

			if (!row) {
				end = i + 1;
				await tick(); // render the newly visible row
				row = rows[i - start];
			}

			const row_height = (height_map[i] = itemHeight || row.offsetHeight);
			content_height += row_height;
			i += 1;
		}

		end = i;

		const remaining = items.length - end;
		average_height = (top + content_height) / end;

		bottom = remaining * average_height;
		height_map.length = items.length;
	}

	async function handle_scroll() {
		const scrollY = viewport.scrollY - contents.offsetTop + extraLoadOffset;

		const old_start = start;

		for (let v = 0; v < rows.length; v += 1) {
			height_map[start + v] = itemHeight || rows[v].offsetHeight;
		}

		let i = 0;
		let y = 0;

		while (i < items.length) {
			const row_height = height_map[i] || average_height;
			if (y + row_height > scrollY) {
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

			if (y > scrollY + viewport_height) break;
		}

		end = i;

		const remaining = items.length - end;
		average_height = y / end;

		while (i < items.length) height_map[i++] = average_height;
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

		// TODO if we overestimated the space these
		// rows would occupy we may need to add some
		// more. maybe we can just call handle_scroll again?
	}

	const nextUntil = async (startEl, endEl) => {
		var siblings = [];
		let elem = startEl.nextElementSibling;
		while (elem) {
			if (elem === endEl) break;
			siblings.push(elem);
			elem = elem.nextElementSibling;
		}

		return siblings;
	};

	const getRows = async () => {
		if (wrapTag) {
			rows = document.getElementsByTagName('svelte-virtual-list-row');
		} else {
			let topPad = document.getElementById('t-' + id);
			let bottomPad = document.getElementById('b-' + id);
			if (topPad && bottomPad) {
				// rows = await nextUntil(topPad, bottomPad);
				rows = document.getElementsByClassName('ffff');
			}
		}
	};

	// trigger initial refresh
	onMount(async () => {
		await getRows();

		mounted = true;
	});
</script>

<svelte:window bind:innerHeight={viewport_height} on:scroll={handle_scroll} />
{#if items.length > 0}
	<div id={'t-' + id} class={topElementClass} bind:this={contents} style="height:{top}px;" />
	<!-- <svelte-virtual-list-contents bind:this={contents} style="padding-top: {top}px; padding-bottom: {bottom}px;"> -->
	{#each visible as row (row.index)}
		{#if wrapTag}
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
