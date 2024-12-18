<script lang="ts">
	import { Checkbox, SvgIcon } from '$lib/services/elements';
	import { hoverElement } from '$lib/services/utilities/general';
	import { onMount, onDestroy } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';
	import { createEventDispatcher } from 'svelte';
	import VirtualList from 'svelte-tiny-virtual-list';
	import WorkersGridCellItem from './WorkersGridCellItem.svelte';

	type T = $$Generic;

	export let items: Array<iAccountNFTAsset>; // Array<T>
	export let headerItems: Array<Workers.GetTableColumnsWorkers>;
	export let itemHeight = 30;
	export let expandedItemHeight = 300;
	export let tableClassName = '';
	export let headerClassName = '';

	const dispatch = createEventDispatcher();
	$: pinnedHeaders = headerItems.filter((header) => header.frozen) as Workers.GetTableColumnsWorkers[];
	$: unpinnedHeaders = headerItems.filter((header) => !header.frozen) as Workers.GetTableColumnsWorkers[];
	$: hoverIndex = -1;
	$: focusedCell = { row: -1, cellKey: '' };

	let isMounted = false;
	let gridContainer: HTMLElement;
	let gridHeader: HTMLElement;
	let lastClickedCheckbox: number | undefined = undefined;
	let shiftIsHeld = false;

	// Add shift key tracking
	const handleKeyDown = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = true;
	};

	const handleKeyUp = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = false;
	};

	onMount(() => {
		$route.allowScroll = false;
		handleHeaderResize();

		isMounted = true;
	});

	onDestroy(() => {
		$route.allowScroll = true;
	});

	const handleHeaderResize = () => {
		console.log('%csrclibcomponentselementsDataGridGridMinimalVirtual.svelte:66 "resize"', 'color: #007acc;', 'resize');
		const gridWidth = gridContainer.clientWidth;
		const staticColsWidth = 70;

		const headerItemsWithWidth = headerItems.filter((header) => header.width);
		const totalWidth = headerItemsWithWidth.reduce((acc, header) => acc + (header.width as number), 0) + staticColsWidth;
		const remainingWidth = gridWidth - totalWidth;
		const remainingHeaders = headerItems.filter((header) => !header.width);
		const widthPerHeader = remainingWidth / remainingHeaders.length;
		remainingHeaders.forEach((header) => {
			header._autoWidth = widthPerHeader;
		});
		headerItems = headerItems;
		console.log('%csrclibcomponentselementsDataGridGridMinimalVirtual.svelte:79 headerItems', 'color: #007acc;', headerItems);
	};

	let resizeTimeout: NodeJS.Timeout | undefined;
	const handleHeaderResizeCaller = () => {
		clearTimeout(resizeTimeout);
		resizeTimeout = setTimeout(handleHeaderResize, 100);
	};

	// function togglePin(header: Header) {
	// 	header.pinned = !header.pinned;
	// 	// Trigger reactivity by reassigning the array
	// 	headerItems = [...headerItems];
	// }

	const handleCheckboxClick = (index: number, checked: boolean) => {
		if (shiftIsHeld && lastClickedCheckbox !== undefined) {
			const start = Math.min(lastClickedCheckbox, index);
			const end = Math.max(lastClickedCheckbox, index);

			const rangeToUpdate = items.slice(start, end + 1);

			for (let item of rangeToUpdate) {
				item['checked'] = checked;
			}

			// Force reactivity
			items = [...items];
		}

		lastClickedCheckbox = index;
	};

	// Add sort state tracking
	type SortDirection = 'asc' | 'desc' | null;
	let sortState: { key: string; direction: SortDirection } = { key: '', direction: null };

	function toggleSort(header: Workers.GetTableColumnsWorkers) {
		if (sortState.key === header.bindName) {
			sortState.direction = sortState.direction === 'asc' ? 'desc' : 'asc';
		} else {
			// New column, start with ascending
			sortState = { key: header.bindName, direction: 'asc' };
		}

		// Sort the items
		items = [...items].sort((a, b) => {
			if (sortState.direction === 'asc') {
				return a[header.bindName] > b[header.bindName] ? 1 : -1;
			} else {
				return a[header.bindName] < b[header.bindName] ? 1 : -1;
			}
		});
	}

	function cellTooltip(item: iAccountNFTAsset, header: Workers.GetTableColumnsWorkers) {
		if (header.format === '~uiIcon~' && item.uiTip) {
			return item.uiTip;
		} else if (item[header.bindName] && item[header.bindName].length > 15) {
			return item[header.bindName];
		}
		return undefined;
	}

	// Add these new functions for resize handling
	let resizing = false;
	let resizeHeader: Workers.GetTableColumnsWorkers | null = null;
	let startX = 0;
	let startWidth = 0;

	function handleResizeStart(e: MouseEvent, header: Workers.GetTableColumnsWorkers) {
		resizing = true;
		resizeHeader = header;
		startX = e.pageX;
		startWidth = header.width || header._autoWidth || 100;

		// Add event listeners
		window.addEventListener('mousemove', handleResizeMove);
		window.addEventListener('mouseup', handleResizeEnd);
	}

	function handleResizeMove(e: MouseEvent) {
		if (!resizing || !resizeHeader) return;

		const diff = e.pageX - startX;
		const newWidth = Math.max(60, startWidth + diff); // Minimum width of 60px

		resizeHeader.width = newWidth;
		resizeHeader._autoWidth = undefined; // Clear auto width
		headerItems = [...headerItems]; // Trigger reactivity
	}

	function handleResizeEnd() {
		resizing = false;
		resizeHeader = null;
		window.removeEventListener('mousemove', handleResizeMove);
		window.removeEventListener('mouseup', handleResizeEnd);
	}

	// Add to onDestroy
	onDestroy(() => {
		$route.allowScroll = true;
		window.removeEventListener('mousemove', handleResizeMove);
		window.removeEventListener('mouseup', handleResizeEnd);
	});
</script>

<div bind:this={gridContainer} id="bbGridMin" class="grid-container {tableClassName}" tabindex="0" tabIndex={0} role="grid">
	<!-- Header Row -->

	{#if isMounted}
		<!-- Virtualized Body -->
		<VirtualList width="100%" height="100%" {items} itemCount={items.length} itemSize={itemHeight} expandItemSize={expandedItemHeight} mode="div">
			<div slot="header" bind:this={gridHeader} class="grid-header {headerClassName}">
				<!-- Pinned Headers -->
				<div class="pinned-columns">
					<div class="grid-tick ns d-flex align-items-center justify-content-center">
						<Checkbox size="sm" />
					</div>
					<div class="grid-lock ns d-flex align-items-center justify-content-center"></div>
					{#each pinnedHeaders as header (header.bindName)}
						<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
							<div>
								{header.displayName}
							</div>
							<div class="header-actions">
								<span class="cursor-pointer" on:click={() => toggleSort(header)}>
									<SvgIcon
										className="text-muted-light"
										size={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 11 : 11) : 8}
										icon={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
										class={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'text-primary' : 'text-primary') : 'text-muted-light'}
									/>
								</span>
								<!-- <span class="cursor-pointer" on:click={() => togglePin(header)}>
								<SvgIcon className="text-primary" size={20} icon="pin-set" />
							</span> -->
							</div>
							<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
						</div>
					{/each}
				</div>
				<!-- Unpinned Headers -->
				<div class="unpinned-columns">
					{#each unpinnedHeaders as header (header.bindName)}
						<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
							<div>
								{header.displayName}
							</div>
							<div class="header-actions">
								<span class="cursor-pointer" on:click={() => toggleSort(header)}>
									<SvgIcon
										className="text-muted-light"
										size={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 11 : 11) : 8}
										icon={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
									/>
								</span>
								<!-- <span class="cursor-pointer" on:click={() => togglePin(header)}>
								<SvgIcon className="text-muted-light" size={20} icon="pin-set" />
							</span> -->
							</div>
							<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
						</div>
					{/each}
				</div>
			</div>

			<div
				data-index={index}
				slot="item"
				let:index
				let:style
				{style}
				class="grid-row"
				use:hoverElement={{ enabled: true, delay: 0 }}
				on:mouseenter={() => (hoverIndex = index)}
				on:mouseleave={() => (hoverIndex = -1)}
				role="cell"
				tabindex={0}
			>
				<!-- Pinned Columns -->
				<div class="pinned-columns">
					<div class="grid-tick ns">
						{#if hoverIndex === index || items[index]['checked']}
							<Checkbox
								size="sm"
								checked={items[index]['checked']}
								on:change={() => {
									items[index]['checked'] = !items[index]['checked'];
									handleCheckboxClick(index, items[index]['checked']);
									items = [...items];
								}}
							/>
						{:else}
							<span class="text-muted-light fs90">{index + 1}</span>
						{/if}
					</div>
					<div class="grid-lock ns">
						<span class="text-muted-light fs90"><SvgIcon size={10} icon="lock" /></span>
					</div>
					{#each pinnedHeaders as header (header.bindName)}
						<div data-key={header.bindName} class="grid-cell" style="width: {header.width || header._autoWidth || 100}px;" role="cell" tabindex="0">
							<WorkersGridCellItem {header} item={items[index]} />
						</div>
					{/each}
				</div>
				<!-- Unpinned Columns -->
				<div class="unpinned-columns">
					{#each unpinnedHeaders as header (header.bindName)}
						<div
							data-key={header.bindName}
							class="grid-cell {focusedCell.row === index && focusedCell.cellKey === header.bindName ? 'focused' : ''}"
							class:data-icon-only={header.format === '~icon~'}
							style="width: {header.width || header._autoWidth || 100}px;"
							role="cell"
							tabindex="0"
						>
							<WorkersGridCellItem {header} item={items[index]} />
						</div>
					{/each}
				</div>
			</div>
		</VirtualList>
	{/if}
</div>

<svelte:window on:resize={handleHeaderResizeCaller} />

<style>
	.grid-container {
		position: sticky;
		overflow: hidden;
		overflow-x: auto;
		min-width: 0;
		height: -webkit-fill-available !important;
		border-right: 1px solid #e8eaed;
		border-bottom: 1px solid #e8eaed;
		border-top-left-radius: 8px;
		border-top-right-radius: 8px;
		border-bottom-left-radius: 8px;
		border-bottom-right-radius: 8px;
		margin-bottom: 20px;
	}
	.grid-header {
		display: flex;
		position: sticky;
		top: 0;
		background: var(--bg-white);
		z-index: 2;
		min-width: 100%;
		border-bottom: 1px solid #e8eaed;
		border-top: 1px solid #e8eaed;
		width: fit-content;
		font-size: 0.7rem;

		font-weight: 600;
		color: #656f7d;
		height: 34px;
	}
	.grid-header .grid-cell {
		background: var(--bg-white);
		min-width: 100px;
	}
	.grid-header .grid-cell.data-icon-only {
		min-width: 60px;
	}
	.grid-header .grid-cell > div {
		padding: 2px 4px;
		font-size: 0.72rem;
	}
	.grid-header .grid-tick,
	.grid-header .grid-lock {
		background: var(--bg-white);
	}
	.pinned-columns,
	.unpinned-columns {
		display: flex;
		overflow-x: visible;
	}
	.pinned-columns {
		position: sticky;
		left: 0;
		z-index: 2;
	}
	.unpinned-columns {
		overflow-x: visible;
		flex: 1;
	}
	.grid-row {
		display: flex;
		min-width: 100%;
		width: fit-content;
		border-bottom: 1px solid #e8eaed;
	}
	.grid-row:last-of-type {
		border-bottom-right-radius: 8px;
		border-bottom-left-radius: 8px;
	}
	.grid-row .pinned-columns {
		position: sticky;
		left: 0;
		z-index: 1;
	}
	.grid-row .unpinned-columns {
		display: flex;
		flex: 1;
	}
	.grid-cell {
		display: flex;
		overflow-x: visible;
		flex-direction: row;
		justify-content: start;
		align-items: center;
		border-right: 1px solid #e8eaed;
		background: var(--bg-white);
		min-width: 100px;
		position: relative;
	}
	.grid-cell.data-icon-only {
		min-width: 60px;
	}

	.grid-tick {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 30px;
		font-size: 11px;
		line-height: 12px;
		background: white;
	}

	.grid-lock {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 20px;
		font-size: 11px;
		line-height: 12px;
		background: white;
	}

	.editCellInput {
		width: 100%;
		min-width: 50px;
	}
	.editCellInput.form-control {
		padding: 2px 4px;
		height: 30px;
		border-radius: 2px;
		font-size: 0.85rem;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		:global(#bbGridMin .grid-row.hover, #bbGridMin .grid-row.hover .grid-cell, #bbGridMin .grid-row.hover .grid-tick, #bbGridMin .grid-row.hover .grid-lock) {
			background-color: #f0f2ff;
		}
	}

	:global(#bbGridMin .scrollbar-track-x) {
		position: fixed !important;
		bottom: 0 !important;
		left: var(--left) !important;
		width: var(--width) !important;
		background: white !important;
		box-shadow: 0 -2px 4px rgba(0, 0, 0, 0.1);
		transition: transform 0.3s ease;
	}

	:global(#bbGridMin .grid-container.scrollbar-at-bottom .scrollbar-track-x) {
		position: absolute !important;
		bottom: 0 !important;
		transform: none !important;
	}

	.grid-cell.focused {
		outline: 2px solid #2196f3;
		outline-offset: -2px;
		background-color: rgb(236, 246, 255);
	}

	.grid-container:focus {
		outline: none;
	}

	.header-actions {
		display: flex;
		gap: 4px;
		margin-left: auto;
	}

	.grid-cell {
		justify-content: space-between;
	}

	.resize-handle {
		position: absolute;
		right: 0;
		top: 0;
		bottom: 0;
		width: 4px;
		cursor: col-resize;
		transition: background-color 0.2s;
		padding: 0 !important;
	}

	.resize-handle:hover {
		background-color: #2196f3;
	}

	/* Add cursor styles for resizing state */
	:global(body.resizing) {
		cursor: col-resize;
		user-select: none;
	}

	/* Prevent text selection while resizing */
	.grid-container {
		user-select: none;
	}
</style>
