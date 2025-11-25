<script lang="ts">
	import { onMount, onDestroy, tick } from 'svelte';
	import { device } from '$lib/services/utilities/general';

	export let items;
	export let itemHeight;
	export let start = 0;
	export let end = 0;
	export let overscanRows = 5;
	export let externalHeaderHeight: number = 0;
	export let noDataMessage: string = 'No data found';
	// local state
	let height_map: any[] = [];
	let rows;
	let viewport: HTMLElement = document.getElementById('bbAppShellMain') as HTMLElement;
	let contents: HTMLElement;
	let gridContainer: HTMLElement;
	let scrollContainer: HTMLDivElement;
	let headerScrollContainer: HTMLDivElement;
	$: viewport_height = 0;
	let visible;
	let mounted;

	let top = 0;
	let bottom = 0;
	let average_height;
	let virtualHeaderHeight;
	let measuredHeaderHeight = 0;
	let itemsLength = items.length;
	let previousItemsLength = 0;
	let horizontalScrollbarHeight = 0;

	// Calculate container offset relative to the scrolling frame (bbAppShellMain)
	function getContainerOffsetTop() {
		if (!viewport || !gridContainer) return 0;
		const containerRect = gridContainer.getBoundingClientRect();
		const viewportRect = viewport.getBoundingClientRect();
		// Constant offset of container within the scrollable content
		return viewport.scrollTop + (containerRect.top - viewportRect.top);
	}

	function getAdjustedScrollTop() {
		if (!viewport || !gridContainer) return 0;
		const adjusted = viewport.scrollTop - getContainerOffsetTop();
		return adjusted < 0 ? 0 : adjusted;
	}

	function updateViewportHeight() {
		if (!viewport || !gridContainer) return;
		const vr = viewport.getBoundingClientRect();
		const cr = gridContainer.getBoundingClientRect();
		// Use the visible space from the container's top within the viewport down to the viewport bottom.
		// This avoids initial clipping when the container hasn't grown with padding yet.
		const topOverlap = Math.max(vr.top, cr.top);
		const height = Math.max(0, vr.bottom - topOverlap);
		viewport_height = height;
	}

	function estimateTotalHeight() {
		// Prefer explicit itemHeight when available
		const base = itemHeight || average_height || (rows && rows[0] ? rows[0].offsetHeight : 0) || 1;
		return (items?.length || 0) * base;
	}

	function getClampedAdjustedScrollTop(virtualHeightCombinedLocal: number) {
		const raw = getAdjustedScrollTop();
		const maxTop = Math.max(estimateTotalHeight() - (virtualHeightCombinedLocal || 0), 0);
		return Math.min(Math.max(raw, 0), maxTop);
	}

	$: visible = items.slice(start, end).map((data, i) => {
		return { index: i + start, data };
	});
	$: virtualHeaderHeight = externalHeaderHeight || measuredHeaderHeight || 0;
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
	let didInitialRefresh = false;
	$: {
		if (mounted && viewport_height && !didInitialRefresh) {
			if (refreshTimeout) clearTimeout(refreshTimeout);
			refreshTimeout = setTimeout(() => {
				refresh(items, virtualHeightCombined, itemHeight, false);
				didInitialRefresh = true;
			}, 100);
		}
	}

	async function refresh(items, virtualHeightCombined, itemHeight, scrollToTop = true) {
		if (!viewport) return;
		let visibleIndex = visible[0]?.index ?? 0;
		visible = [];
		end = 0;
		start = 0;
		// Do not change frame scroll position during refresh; compute based on current scroll
		await tick(); // wait until the DOM is up to date

		updateViewportHeight();
		const adjustedScrollTop = getClampedAdjustedScrollTop(virtualHeightCombined);
		let content_height = top - adjustedScrollTop;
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
		bottom = Math.max(remaining * average_height, 0);

		height_map.length = items.length;
	}

	async function handle_scroll() {
		// request animation
		requestAnimationFrame(() => {
			updateViewportHeight();
			const adjustedScrollTop = getClampedAdjustedScrollTop(virtualHeightCombined);

			const old_start = start;

			for (let v = 0; v < rows.length; v += 1) {
				height_map[start + v] = itemHeight || rows[v].offsetHeight;
			}

			let i = 0;
			let y = 0;

			while (i < items.length) {
				const row_height = height_map[i] || average_height;
				if (y + row_height > adjustedScrollTop) {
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
				if (y > adjustedScrollTop + virtualHeightCombined + average_height) {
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
			bottom = Math.max(Math.ceil(c), 0);

			// TODO if we overestimated the space these
			// rows would occupy we may need to add some
			// more. maybe we can just call handle_scroll again?
		});
	}

	export async function scrollToIndex(index, opts) {
		const { scrollLeft } = viewport;
		const itemsDelta = index - start;
		const _itemHeight = itemHeight || average_height;
		const distance = itemsDelta * _itemHeight;
		const leftPosition = scrollLeft ?? 0;
		opts = {
			left: leftPosition,
			top: getContainerOffsetTop() + distance,
			behavior: 'smooth',
			...opts
		};
		viewport.scrollTo(opts);
		handle_scroll();
	}

	// Removed keydown-based automatic scrolling to avoid unexpected jumps
	// trigger initial refresh
	onMount(() => {
		if ($device.desktop || $device.pwa_standalone) {
			viewport = document.getElementById('bbAppShellMain') as HTMLElement;
		} else {
			viewport = document.body;
		}
		rows = contents?.children ?? [];
		mounted = true;
		viewport.addEventListener('scroll', handle_scroll);

		// Sync header horizontal scroll with body scroll
		if (scrollContainer && headerScrollContainer) {
			scrollContainer.addEventListener('scroll', () => {
				headerScrollContainer.scrollLeft = scrollContainer.scrollLeft;
			});
			// Also sync the reverse direction (in case user scrolls the header directly)
			headerScrollContainer.addEventListener('scroll', () => {
				scrollContainer.scrollLeft = headerScrollContainer.scrollLeft;
			});
		}

		// initialize viewport height metrics
		updateViewportHeight();

		// observe size changes on viewport and container
		try {
			if (typeof ResizeObserver !== 'undefined') {
				const ro = new ResizeObserver(() => {
					updateViewportHeight();
					handle_scroll();
				});
				if (viewport) ro.observe(viewport);
				if (gridContainer) ro.observe(gridContainer);
				// store on element to clean up later
				(gridContainer as any).__vl_ro = ro;
			}
		} catch {}
	});

	onDestroy(() => {
		// Clean up keyboard listener
		viewport.removeEventListener('scroll', handle_scroll);
		if (scrollContainer && headerScrollContainer) {
			scrollContainer.removeEventListener('scroll', () => {
				headerScrollContainer.scrollLeft = scrollContainer.scrollLeft;
			});
			headerScrollContainer.removeEventListener('scroll', () => {
				scrollContainer.scrollLeft = headerScrollContainer.scrollLeft;
			});
		}
		try {
			const ro: ResizeObserver | undefined = (gridContainer as any)?.__vl_ro;
			ro?.disconnect();
			// no-op
		} catch {}
	});

	export function getViewportElement(): HTMLElement {
		return gridContainer as HTMLElement;
	}

	export function getHorizontalScrollElement(): HTMLElement | undefined {
		return scrollContainer as HTMLElement;
	}
</script>

<svelte-virtual-list-viewport bind:this={gridContainer}>
	<!-- Sticky header container - scrolls horizontally via JS sync -->
	<div
		class="vl-header-scroll scrollbar-thin btlr btrr"
		bind:this={headerScrollContainer}
		style="overflow-x: auto; overflow-y: hidden; position: sticky; top: var(--app-header-height, 0px); z-index: 2; "
	>
		<vlh bind:offsetHeight={measuredHeaderHeight}>
			<slot name="header" />
		</vlh>
	</div>
	<!-- Body scroll container -->
	<div class="vl-scroll scrollbar-thin" bind:this={scrollContainer}>
		{#if Array.isArray(items) && items.length}
			<vlc bind:this={contents} style="padding-top: {top}px; padding-bottom: {bottom}px; width:100%;">
				{#each visible as row}
					<!-- <vlr style="height:{itemHeight || average_height}px	"> -->
					<slot name="item" item={row.data} index={row.index} style="height:{itemHeight || average_height}px;">--</slot>
					<!-- </vlr> -->
				{/each}
			</vlc>
		{:else}
			<div class="d-flex flex-column gap-1 bg-frame shadow_s b-r p-3 ai-c jc-c text-center fs90 bt-1 bb-1 btl0 btr0">
				<span class=" t-6">{noDataMessage}</span>
			</div>
		{/if}
	</div>
	<!-- <slot name="footer" /> -->
</svelte-virtual-list-viewport>

<style>
	svelte-virtual-list-viewport {
		position: relative;
		overflow: visible;
		display: block;
		scrollbar-width: thin;
	}

	.vl-scroll,
	.vl-header-scroll {
		overflow-x: auto;
		overflow-y: visible;
	}

	.vl-header-scroll {
		scrollbar-width: none; /* Hide scrollbar on header */
	}

	.vl-header-scroll::-webkit-scrollbar {
		display: none; /* Hide scrollbar on header for webkit browsers */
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
