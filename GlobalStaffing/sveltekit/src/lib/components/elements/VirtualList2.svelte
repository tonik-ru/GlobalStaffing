<script lang="ts">
	import { onMount, onDestroy, tick } from 'svelte';

	// props
	export let items;
	export let height: number | string = '100%';
	export let itemHeight;
	// read-only, but visible to consumers via bind:start
	export let start = 0;
	export let end = 0;
	// local state
	let height_map: any[] = [];
	let rows;
	let viewport: HTMLElement;
	let contents: HTMLElement;
	$: viewport_height = 0;
	let visible;
	let mounted;

	let top = 0;
	let bottom = 0;
	let average_height;
	let virtualHeaderHeight;
	let itemsLength = items.length;
	let previousItemsLength = 0;
	let horizontalScrollbarHeight = 0;

	$: visible = items.slice(start, end).map((data, i) => {
		return { index: i + start, data };
	});
	$: virtualHeightCombined = viewport_height - virtualHeaderHeight;

	// Calculate horizontal scrollbar height
	function getHorizontalScrollbarHeight() {
		if (!viewport) return 0;

		// Calculate scrollbar height by comparing offset and client heights
		const hasHorizontalScrollbar = viewport.scrollWidth > viewport.clientWidth;
		if (!hasHorizontalScrollbar) return 0;

		// Get the height of the horizontal scrollbar
		return viewport.offsetHeight - viewport.clientHeight;
	}

	// whenever `items` changes, invalidate the current heightmap
	// $: if (mounted) refresh(items, virtualHeightCombined, itemHeight);
	$: if (mounted && items && items.length !== previousItemsLength) {
		refresh(items, virtualHeightCombined, itemHeight);
		previousItemsLength = items.length;
	}

	let refreshTimeout: NodeJS.Timeout | undefined;
	$: {
		if (mounted && viewport_height) {
			if (refreshTimeout) clearTimeout(refreshTimeout);
			refreshTimeout = setTimeout(() => {
				refresh(items, virtualHeightCombined, itemHeight, false);
			}, 100);
		}
	}

	async function refresh(items, virtualHeightCombined, itemHeight, scrollToTop = true) {
		if (!viewport) return;
		let visibleIndex = visible[0]?.index ?? 0;
		visible = [];
		end = 0;
		start = 0;
		const { scrollTop } = viewport;
		if (scrollToTop) {
			viewport?.scrollTo({ top: 0, behavior: 'auto' });
		}
		const isStartOverflow = items.length < start;

		if (isStartOverflow) {
			await scrollToIndex(items.length - 1, { behavior: 'auto' });
		}

		await tick(); // wait until the DOM is up to date

		let content_height = top - scrollTop;
		let i = start;

		while (content_height < virtualHeightCombined && i < items.length) {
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

		// Update horizontal scrollbar height
		horizontalScrollbarHeight = getHorizontalScrollbarHeight();
		bottom = remaining * average_height + virtualHeightCombined - horizontalScrollbarHeight;

		height_map.length = items.length;

		if (!scrollToTop) {
			await scrollToIndex(visibleIndex, { behavior: 'auto' });
		}
	}

	async function handle_scroll() {
		// request animation
		requestAnimationFrame(() => {
			const { scrollTop } = viewport;

			const old_start = start;

			for (let v = 0; v < rows.length; v += 1) {
				height_map[start + v] = itemHeight || rows[v].offsetHeight;
			}

			let i = 0;
			let y = 0;

			while (i < items.length) {
				const row_height = height_map[i] || average_height;
				if (y + row_height > scrollTop) {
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

				// Changed condition: Add one viewport height worth of items
				if (y > scrollTop + virtualHeightCombined + average_height) {
					break;
				}
			}

			end = Math.min(i, items.length);
			let remaining = items.length - end;
			average_height = y / end;
			if (remaining < 0) {
				remaining = 0;
			}

			while (i < items.length) height_map[i++] = average_height;

			// Update horizontal scrollbar height before calculating bottom padding
			horizontalScrollbarHeight = getHorizontalScrollbarHeight();
			const c = remaining * average_height;
			bottom = Math.ceil(c + virtualHeightCombined - horizontalScrollbarHeight);

			// TODO if we overestimated the space these
			// rows would occupy we may need to add some
			// more. maybe we can just call handle_scroll again?
		});
	}

	export async function scrollToIndex(index, opts) {
		const { scrollTop, scrollHeight, scrollLeft } = viewport;
		const itemsDelta = index - start;
		const _itemHeight = itemHeight || average_height;
		const distance = itemsDelta * _itemHeight;
		const leftPosition = scrollLeft ?? 0;
		opts = {
			left: leftPosition,
			top: distance,
			behavior: 'smooth',
			...opts
		};
		viewport.scrollTo(opts);
		handle_scroll();
	}

	function handleKeydown(event: KeyboardEvent) {
		if (event.key === 'End') {
			event.preventDefault();
			viewport.scrollTo({ top: viewport.scrollHeight + 500 });
		} else if (event.key === 'Home') {
			event.preventDefault();
			viewport.scrollTo({ top: 0 });
		}
	}
	// trigger initial refresh
	onMount(() => {
		rows = contents.children ?? [];
		mounted = true;
		window.addEventListener('keydown', handleKeydown);
	});

	onDestroy(() => {
		// Clean up keyboard listener
		window.removeEventListener('keydown', handleKeydown);
	});
</script>

<svelte-virtual-list-viewport bind:this={viewport} bind:offsetHeight={viewport_height} on:scroll={handle_scroll} style="height: {typeof height === 'number' ? height + 'px' : height};">
	<vlh bind:offsetHeight={virtualHeaderHeight}>
		<slot name="header" />
	</vlh>
	<vlc bind:this={contents} style="padding-top: {top}px; padding-bottom: {bottom}px; position:absolute; height:calc(100% - {virtualHeaderHeight}px); width:100%;">
		{#each visible as row}
			<!-- <vlr style="height:{itemHeight || average_height}px	"> -->
			<slot name="item" item={row.data} index={row.index} style="height:{itemHeight || average_height}px;">--</slot>
			<!-- </vlr> -->
		{/each}
	</vlc>
	<!-- <slot name="footer" /> -->
</svelte-virtual-list-viewport>

<style>
	svelte-virtual-list-viewport {
		position: relative;
		overflow-y: scroll;
		-webkit-overflow-scrolling: touch;
		display: block;
		scrollbar-width: thin;
		min-height: 200px;
	}

	vlc {
		will-change: padding;
		transition: padding 0s;
		transform: translateZ(0);
	}
	:global(vlc > *) {
		transform: translateZ(0);
	}

	vlc,
	vlr {
		display: block;
	}

	vlr {
		overflow: hidden;
	}
</style>
