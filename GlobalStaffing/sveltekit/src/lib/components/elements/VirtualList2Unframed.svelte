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
	let stickyScrollbar: HTMLDivElement;
	let stickyScrollbarInner: HTMLDivElement;
	let showStickyScrollbar = false;
	let stickyScrollbarWidth = 0;
	let stickyScrollbarLeft = 0;
	let stickyScrollbarContainerWidth = 0;
	$: viewport_height = 0;
	let visible;
	let mounted;
	let isMobileBodyScroll = false;

	function getScrollTop(): number {
		if (isMobileBodyScroll) {
			return window.scrollY || document.documentElement.scrollTop || 0;
		}
		return viewport?.scrollTop || 0;
	}

	function getViewportRect(): { top: number; bottom: number; height: number } {
		if (isMobileBodyScroll) {
			return {
				top: 0,
				bottom: window.innerHeight,
				height: window.innerHeight
			};
		}
		if (!viewport) return { top: 0, bottom: 0, height: 0 };
		const rect = viewport.getBoundingClientRect();
		return { top: rect.top, bottom: rect.bottom, height: rect.height };
	}

	let top = 0;
	let bottom = 0;
	let average_height;
	let virtualHeaderHeight;
	let measuredHeaderHeight = 0;
	let itemsLength = items.length;
	let previousItemsLength = 0;
	let horizontalScrollbarHeight = 0;

	// Pre-calculate total height to prevent layout shifts
	$: estimatedTotalHeight = (items?.length || 0) * (itemHeight || average_height || 30);
	// Track if the grid has been scrolled into view to avoid initial jumps
	let hasBeenInView = false;
	let lastContainerOffset: number | null = null;
	// Track render stability - only allow bottom to reach 0 after stable renders
	let stableRenderCount = 0;
	let lastBottom: number | null = null;
	// Track scroll position to limit bottom changes based on scroll delta
	let lastScrollTop: number = 0;
	// Scroll reconciliation - ensures rows are rendered after fast scrolling
	let scrollReconcileTimeout: ReturnType<typeof setTimeout> | null = null;
	let isScrolling = false;
	let pendingScrollUpdate = false;

	// Calculate container offset relative to the scrolling frame (bbAppShellMain or window)
	// Cache the offset to prevent fluctuations during scroll
	function getContainerOffsetTop() {
		if (!gridContainer) return lastContainerOffset ?? 0;
		const containerRect = gridContainer.getBoundingClientRect();
		const viewportRect = getViewportRect();
		const scrollTop = getScrollTop();
		// Constant offset of container within the scrollable content
		const offset = scrollTop + (containerRect.top - viewportRect.top);

		// Cache the offset once the grid is in view to prevent recalculation jitter
		if (lastContainerOffset === null || !hasBeenInView) {
			lastContainerOffset = offset;
		}

		return lastContainerOffset;
	}

	function getAdjustedScrollTop() {
		if (!gridContainer) return 0;
		const containerOffset = getContainerOffsetTop();
		const scrollTop = getScrollTop();
		const adjusted = scrollTop - containerOffset;
		return adjusted < 0 ? 0 : adjusted;
	}

	// Check if grid is in or near the viewport
	function isInViewport(): boolean {
		if (!gridContainer) return false;
		const containerRect = gridContainer.getBoundingClientRect();
		const viewportRect = getViewportRect();
		// Consider it "in view" if it's within 200px of the viewport
		return containerRect.bottom > viewportRect.top - 200 && containerRect.top < viewportRect.bottom + 200;
	}

	function updateViewportHeight() {
		if (!gridContainer) return;
		const vr = getViewportRect();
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

	function updateStickyScrollbar() {
		if (!scrollContainer) return;
		const hasHorizontalScroll = scrollContainer.scrollWidth > scrollContainer.clientWidth;
		if (!hasHorizontalScroll) {
			showStickyScrollbar = false;
			return;
		}
		const scrollContainerRect = scrollContainer.getBoundingClientRect();
		stickyScrollbarWidth = scrollContainer.scrollWidth;
		stickyScrollbarLeft = scrollContainerRect.left;
		stickyScrollbarContainerWidth = scrollContainerRect.width;
		const windowHeight = window.innerHeight;
		const wasHidden = !showStickyScrollbar;
		showStickyScrollbar = scrollContainerRect.bottom > windowHeight + 10;
		if (wasHidden && showStickyScrollbar && stickyScrollbar) {
			requestAnimationFrame(() => {
				if (stickyScrollbar) stickyScrollbar.scrollLeft = scrollContainer.scrollLeft;
			});
		}
	}

	function syncStickyToMain() {
		if (!scrollContainer || !stickyScrollbar) return;
		stickyScrollbar.scrollLeft = scrollContainer.scrollLeft;
	}

	function syncMainToSticky() {
		if (!scrollContainer || !stickyScrollbar) return;
		scrollContainer.scrollLeft = stickyScrollbar.scrollLeft;
		if (headerScrollContainer) {
			headerScrollContainer.scrollLeft = stickyScrollbar.scrollLeft;
		}
	}

	// whenever `items` changes, invalidate the current heightmap
	// $: if (mounted) refresh(items, virtualHeightCombined, itemHeight);
	$: if (mounted && items && items.length !== previousItemsLength) {
		// Reset container offset cache on significant item changes
		if (Math.abs(items.length - previousItemsLength) > 10) {
			lastContainerOffset = null;
		}
		// Reset stability tracking when items change
		stableRenderCount = 0;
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

			const row_height = (height_map[i] = itemHeight || row?.offsetHeight || 30);
			content_height += row_height;
			i += 1;
		}

		end = i;

		const remaining = items.length - end;
		const newAverageHeight = end > 0 ? (top + content_height) / end : itemHeight || 30;

		// Smoothly update average_height during refresh
		if (average_height && hasBeenInView) {
			average_height = average_height * 0.5 + newAverageHeight * 0.5;
		} else {
			average_height = newAverageHeight;
		}

		// Update horizontal scrollbar height
		horizontalScrollbarHeight = getHorizontalScrollbarHeight();

		// Calculate new bottom padding
		const calculatedBottom = Math.max(remaining * average_height, 0);

		// Calculate safe minimum bottom
		const renderedHeight = end * (average_height || itemHeight || 30);
		const estimatedTotal = items.length * (average_height || itemHeight || 30);
		const safeMinBottom = Math.max(0, estimatedTotal - renderedHeight - top);

		let newBottom = calculatedBottom;

		// During initial renders, use safe minimum to prevent jumps
		if (!hasBeenInView) {
			// Grid not in view yet - use estimated total
			newBottom = Math.max(safeMinBottom, calculatedBottom);
		} else if (calculatedBottom === 0 && stableRenderCount < 3 && items.length > end) {
			// Don't trust bottom = 0 until stable
			newBottom = Math.max(safeMinBottom, lastBottom || calculatedBottom);
		} else if (lastBottom !== null && calculatedBottom < lastBottom) {
			// Limit how fast bottom can decrease
			const maxDecrease = Math.max(average_height || itemHeight || 30, viewport_height * 0.2);
			newBottom = Math.max(calculatedBottom, lastBottom - maxDecrease);
		}

		// Never let bottom be exactly 0 - keep minimum 1px to prevent scroll anchoring issues
		newBottom = Math.max(newBottom, 1);

		lastBottom = newBottom;
		bottom = newBottom;

		height_map.length = items.length;
	}

	// Core scroll calculation logic - extracted for reuse
	function calculateVisibleRange() {
		// Always refresh rows reference before calculations
		rows = contents?.children ?? [];

		updateViewportHeight();
		const adjustedScrollTop = getClampedAdjustedScrollTop(virtualHeightCombined);

		// Calculate scroll delta to limit bottom changes proportionally
		const currentScrollTop = getScrollTop();
		const scrollDelta = Math.abs(currentScrollTop - lastScrollTop);
		lastScrollTop = currentScrollTop;

		// Update height map for currently rendered rows
		if (rows && rows.length) {
			for (let v = 0; v < rows.length; v += 1) {
				if (rows[v]) {
					height_map[start + v] = itemHeight || rows[v].offsetHeight;
				}
			}
		}

		let i = 0;
		let y = 0;

		// Find start index
		while (i < items.length) {
			const row_height = height_map[i] || average_height || itemHeight || 30;
			if (y + row_height > adjustedScrollTop) {
				start = i;
				top = y;
				break;
			}
			y += row_height;
			i += 1;
		}

		// Find end index - render extra rows for smoother scrolling
		const overscan = Math.max(overscanRows, 3); // Minimum 3 rows overscan
		let visibleEnd = i;

		while (i < items.length) {
			y += height_map[i] || average_height || itemHeight || 30;
			i += 1;

			// Add overscan rows beyond viewport for smoother fast scrolling
			if (y > adjustedScrollTop + virtualHeightCombined + (average_height || itemHeight || 30) * overscan) {
				break;
			}
			visibleEnd = i;
		}

		end = Math.min(i, items.length);
		let remaining = items.length - end;
		const newAverageHeight = end > 0 ? y / end : itemHeight || 30;

		// Smoothly update average_height to prevent sudden changes
		if (average_height) {
			average_height = average_height * 0.7 + newAverageHeight * 0.3;
		} else {
			average_height = newAverageHeight;
		}

		if (remaining < 0) {
			remaining = 0;
		}

		// Fill remaining height_map entries
		while (i < items.length) height_map[i++] = average_height;

		// Update horizontal scrollbar height before calculating bottom padding
		horizontalScrollbarHeight = getHorizontalScrollbarHeight();
		const calculatedBottom = Math.max(Math.ceil(remaining * average_height), 0);

		// Track stability - only trust bottom = 0 after several consistent renders
		if (calculatedBottom === 0) {
			stableRenderCount++;
		} else {
			stableRenderCount = 0;
		}

		// Calculate safe minimum bottom based on estimated total height
		const renderedHeight = end * (average_height || itemHeight || 30);
		const estimatedTotal = items.length * (average_height || itemHeight || 30);
		const safeMinBottom = Math.max(0, estimatedTotal - renderedHeight - top);

		let newBottom = calculatedBottom;

		// Only allow bottom to be 0 if we've had multiple stable renders
		if (calculatedBottom === 0 && stableRenderCount < 3 && items.length > end) {
			newBottom = Math.max(safeMinBottom, lastBottom || 0);
		}

		// Prevent large sudden decreases in bottom padding
		if (lastBottom !== null && newBottom < lastBottom) {
			const baseDecrease = average_height || itemHeight || 30;
			const scrollBasedDecrease = Math.max(scrollDelta * 1.5, baseDecrease);
			const maxDecrease = Math.min(scrollBasedDecrease, lastBottom - calculatedBottom);
			newBottom = Math.max(calculatedBottom, lastBottom - maxDecrease);
		}

		// Never let bottom be exactly 0 - keep minimum 1px
		newBottom = Math.max(newBottom, 1);

		lastBottom = newBottom;
		bottom = newBottom;

		return { adjustedScrollTop, scrollDelta };
	}

	// Schedule a reconciliation after scrolling stops
	function scheduleReconcile() {
		if (scrollReconcileTimeout) {
			clearTimeout(scrollReconcileTimeout);
		}

		// After scrolling stops, do a final reconciliation to ensure all rows are rendered
		scrollReconcileTimeout = setTimeout(() => {
			isScrolling = false;
			// Force recalculation to catch any missed rows
			if (mounted && (hasBeenInView || isInViewport())) {
				// First pass: recalculate range
				calculateVisibleRange();
				// Force Svelte reactivity update by reassigning visible
				visible = items.slice(start, end).map((data, i) => ({ index: i + start, data }));

				// Second pass after a short delay to catch any stragglers
				// This handles cases where DOM wasn't ready on first pass
				requestAnimationFrame(() => {
					if (mounted) {
						rows = contents?.children ?? [];
						calculateVisibleRange();
					}
				});
			}
		}, 50); // 50ms after last scroll event - faster reconciliation
	}

	async function handle_scroll() {
		// Check if the grid is now in view
		const inView = isInViewport();
		if (inView && !hasBeenInView) {
			hasBeenInView = true;
			lastContainerOffset = null;
			getContainerOffsetTop();
		}

		// Skip processing if not in view to prevent unnecessary calculations
		if (!inView && !hasBeenInView) {
			return;
		}

		isScrolling = true;
		updateStickyScrollbar();

		// Always schedule reconciliation for after scroll stops
		scheduleReconcile();

		// Use requestAnimationFrame to batch scroll updates for performance
		// Only schedule one RAF at a time, but always process the latest scroll position
		if (!pendingScrollUpdate) {
			pendingScrollUpdate = true;
			requestAnimationFrame(() => {
				pendingScrollUpdate = false;
				if (mounted) {
					calculateVisibleRange();
					// Re-check rows reference after DOM might have updated
					rows = contents?.children ?? [];
				}
			});
		}
	}

	export async function scrollToIndex(index, opts) {
		const scrollLeft = isMobileBodyScroll ? window.scrollX : viewport?.scrollLeft || 0;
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
		if (isMobileBodyScroll) {
			window.scrollTo(opts);
		} else {
			viewport.scrollTo(opts);
		}
		handle_scroll();
	}

	// Removed keydown-based automatic scrolling to avoid unexpected jumps
	// trigger initial refresh
	onMount(() => {
		if ($device.desktop || $device.pwa_standalone) {
			viewport = document.getElementById('bbAppShellMain') as HTMLElement;
			isMobileBodyScroll = false;
		} else {
			viewport = document.body;
			isMobileBodyScroll = true;
		}
		rows = contents?.children ?? [];
		mounted = true;

		// Initialize average_height with itemHeight to prevent NaN calculations
		if (!average_height && itemHeight) {
			average_height = itemHeight;
		}

		// Pre-calculate initial bottom padding to prevent sudden changes when scrolling into view
		if (items?.length) {
			const estimatedHeight = itemHeight || 30;
			const initialBottom = Math.max(items.length * estimatedHeight, 0);
			bottom = initialBottom;
			lastBottom = initialBottom;
		}

		// Initialize scroll tracking
		lastScrollTop = getScrollTop();

		// Attach scroll listener to window on mobile (body scroll), viewport element on desktop
		if (isMobileBodyScroll) {
			window.addEventListener('scroll', handle_scroll, { passive: true });
		} else {
			viewport.addEventListener('scroll', handle_scroll, { passive: true });
		}

		// Sync header horizontal scroll with body scroll
		if (scrollContainer && headerScrollContainer) {
			scrollContainer.addEventListener(
				'scroll',
				() => {
					headerScrollContainer.scrollLeft = scrollContainer.scrollLeft;
					syncStickyToMain();
				},
				{ passive: true }
			);
			// Also sync the reverse direction (in case user scrolls the header directly)
			headerScrollContainer.addEventListener(
				'scroll',
				() => {
					scrollContainer.scrollLeft = headerScrollContainer.scrollLeft;
				},
				{ passive: true }
			);
		}

		window.addEventListener('scroll', updateStickyScrollbar, { passive: true });
		window.addEventListener('resize', updateStickyScrollbar, { passive: true });
		setTimeout(updateStickyScrollbar, 200);

		// initialize viewport height metrics
		updateViewportHeight();

		// Check initial visibility
		if (isInViewport()) {
			hasBeenInView = true;
			getContainerOffsetTop();
		}

		// observe size changes on viewport and container
		try {
			if (typeof ResizeObserver !== 'undefined') {
				const ro = new ResizeObserver(() => {
					updateViewportHeight();
					updateStickyScrollbar();
					// Only handle scroll if in view to prevent unnecessary recalculations
					if (hasBeenInView || isInViewport()) {
						calculateVisibleRange();
					}
				});
				if (viewport) ro.observe(viewport);
				if (gridContainer) ro.observe(gridContainer);
				if (scrollContainer) ro.observe(scrollContainer);
				// store on element to clean up later
				(gridContainer as any).__vl_ro = ro;
			}
		} catch {}
	});

	onDestroy(() => {
		// Clean up scroll listener based on mode
		if (isMobileBodyScroll) {
			window.removeEventListener('scroll', handle_scroll);
		} else {
			viewport?.removeEventListener('scroll', handle_scroll);
		}

		// Clean up reconciliation timeout
		if (scrollReconcileTimeout) {
			clearTimeout(scrollReconcileTimeout);
		}

		if (scrollContainer && headerScrollContainer) {
			scrollContainer.removeEventListener('scroll', () => {
				headerScrollContainer.scrollLeft = scrollContainer.scrollLeft;
			});
			headerScrollContainer.removeEventListener('scroll', () => {
				scrollContainer.scrollLeft = headerScrollContainer.scrollLeft;
			});
		}

		window.removeEventListener('scroll', updateStickyScrollbar);
		window.removeEventListener('resize', updateStickyScrollbar);

		try {
			const ro: ResizeObserver | undefined = (gridContainer as any)?.__vl_ro;
			ro?.disconnect();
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
			<vlc bind:this={contents} style="padding-top: {top}px; padding-bottom: {bottom}px; width:100%; min-height: {estimatedTotalHeight}px;">
				{#each visible as row}
					<!-- <vlr style="height:{itemHeight || average_height}px	"> -->
					<slot name="item" item={row.data} index={row.index} style="height:{itemHeight || average_height}px;">--</slot>
					<!-- </vlr> -->
				{/each}
			</vlc>
		{:else}
			<div class="bg-frame shadow_s b-r fs90 bt-1 bb-1 btl0 btr0 flex flex-col items-center justify-center gap-1 p-3 text-center">
				<span class=" t-6">{noDataMessage}</span>
			</div>
		{/if}
	</div>
</svelte-virtual-list-viewport>

{#if showStickyScrollbar}
	<div class="vl-sticky-scrollbar scrollbar-thin" bind:this={stickyScrollbar} on:scroll={syncMainToSticky} style="left: {stickyScrollbarLeft}px; width: {stickyScrollbarContainerWidth}px;">
		<div bind:this={stickyScrollbarInner} class="vl-sticky-scrollbar-inner" style="width: {stickyScrollbarWidth}px;"></div>
	</div>
{/if}

<style>
	svelte-virtual-list-viewport {
		position: relative;
		overflow: visible;
		display: block;
		scrollbar-width: thin;
		/* Prevent scroll anchoring issues in Firefox */
		overflow-anchor: none;
		/* Contain layout changes to prevent affecting parent scroll */
		contain: layout style;
	}

	.vl-scroll,
	.vl-header-scroll {
		overflow-x: auto;
		overflow-y: hidden;
		width: calc(100% - 1px);
		overflow-anchor: none;
	}

	.vl-header-scroll {
		scrollbar-width: none; /* Hide scrollbar on header */
	}

	.vl-header-scroll::-webkit-scrollbar {
		display: none; /* Hide scrollbar on header for webkit browsers */
	}

	.vl-sticky-scrollbar {
		position: fixed;
		bottom: 0;
		z-index: 3;
		overflow-x: auto;
		overflow-y: hidden;
		background: var(--bg-frame, #fff);
		border-top: 1px solid var(--border-color, #e0e0e0);
		scrollbar-width: thin;
		height: 17px;
	}

	.vl-sticky-scrollbar-inner {
		height: 17px;
	}

	vlc {
		/* Removed will-change: padding as it can cause rendering issues in Firefox */
		/* Use transform for GPU acceleration instead */
		transform: translateZ(0);
		/* Prevent scroll anchoring on content container */
		overflow-anchor: none;
	}
	:global(vlc > *) {
		transform: translateZ(0);
		/* Each row should not be an anchor */
		overflow-anchor: none;
	}

	vlc,
	vlr {
		display: block;
	}

	vlr {
		overflow: hidden;
		overflow-anchor: none;
	}
</style>
