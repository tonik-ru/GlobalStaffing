<script lang="ts">
	import { Checkbox, SvgIcon, Context } from '$lib/services/elements';
	import { hoverElement, protectGenericClickableElements } from '$lib/services/utilities/general';
	import { onMount, onDestroy } from 'svelte';
	import { route } from '$lib/services/utilities/stores';
	import { createEventDispatcher } from 'svelte';
	// import VirtualList from 'svelte-tiny-virtual-list';
	import WorkersGridCellItem from './WorkersGridCellItem.svelte';
	import VirtualList2 from '$lib/components/elements/VirtualList2.svelte';
	// import VirtualScroll from 'svelte-virtual-scroll-list';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';

	type T = $$Generic;

	export let items: Array<iAccountNFTAsset>; // Array<T>
	export let headerItems: Array<Workers.GetTableColumnsWorkers>;
	export let itemHeight = 30;
	export let expandedItemHeight = 300;
	export let tableClassName = '';
	export let headerClassName = '';
	export let activeRowAssetID = 0;

	let body: HTMLElement;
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
	let isSelectingText = false;

	// Add shift key tracking
	const handleKeyDown = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = true;
	};

	const handleKeyUp = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = false;
	};

	onMount(() => {
		body = document.body;
		$route.allowScroll = false;
		handleHeaderResize();

		isMounted = true;

		document.addEventListener('keydown', handleKeyDown);
		document.addEventListener('keyup', handleKeyUp);
		document.addEventListener('selectionchange', handleSelectingText);
	});

	onDestroy(() => {
		$route.allowScroll = true;
		document.removeEventListener('keydown', handleKeyDown);
		document.removeEventListener('keyup', handleKeyUp);
		document.removeEventListener('selectionchange', handleSelectingText);
	});

	const handleHeaderResize = () => {
		const gridWidth = gridContainer.clientWidth;
		const staticColsWidth = 70;

		const headerItemsWithWidth = headerItems.filter((header) => header.width);
		console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsWorkersGrid.svelte:66 headerItemsWithWidth', 'color: #007acc;', headerItemsWithWidth);
		const totalWidth = headerItemsWithWidth.reduce((acc, header) => acc + (header.width as number), 0) + staticColsWidth;
		const remainingWidth = gridWidth - totalWidth;
		const remainingHeaders = headerItems.filter((header) => !header.width);
		const widthPerHeader = remainingWidth / remainingHeaders.length;
		remainingHeaders.forEach((header) => {
			header._autoWidth = widthPerHeader;
		});
		headerItems = headerItems;
	};

	let resizeTimeout: NodeJS.Timeout | undefined;
	const handleHeaderResizeCaller = () => {
		clearTimeout(resizeTimeout);
		resizeTimeout = setTimeout(handleHeaderResize, 100);
	};

	function toggleVisible(header: Workers.GetTableColumnsWorkers) {
		header.visible = !header.visible;
		headerItems = [...headerItems];
	}

	function togglePin(header: Workers.GetTableColumnsWorkers) {
		header.frozen = !header.frozen;
		headerItems = [...headerItems];
	}

	const handleCheckboxClickAll = () => {
		const areAllChecked = items.every((item) => item['checked']);
		items.forEach((item) => {
			item['checked'] = !areAllChecked;
		});
		console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsWorkersGrid.svelte:93 "asdads"', 'color: #007acc;', 'asdads');
		items = [...items];
	};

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

	// Sorting
	const headerContextItems = (header: Workers.GetTableColumnsWorkers) => {
		return [
			{ text: header.visible ? 'Hide Column' : 'Show Column', icon: 'eye', onClick: () => toggleVisible(header) },
			{ text: header.frozen ? 'Unpin Column' : 'Pin Column', icon: 'pin', onClick: () => togglePin(header) },
			{ text: 'Sort Ascending', icon: 'sort-amount-asc', onClick: () => toggleSort(header, 'asc') },
			{ text: 'Sort Descending', icon: 'sort-amount-desc', onClick: () => toggleSort(header, 'desc') },
			{ text: 'Clear Sort', icon: 'trash-o', onClick: () => toggleSort(header) }
		];
	};

	function toggleSort(header: Workers.GetTableColumnsWorkers, direction?: 'asc' | 'desc') {
		// const headers = document.querySelectorAll('.grid-cell');
		// headers.forEach((header) => header.classList.remove('dragging', 'drag-over'));

		// Sort the items
		items = [...items].sort((a, b) => {
			// Get the values to compare
			const aVal = a[header.bindName];
			const bVal = b[header.bindName];

			// Handle null/undefined values
			if (aVal == null && bVal == null) return 0;
			if (aVal == null) return direction === 'asc' ? -1 : 1;
			if (bVal == null) return direction === 'asc' ? 1 : -1;

			// Handle numbers and numeric strings
			const aNum = Number(aVal);
			const bNum = Number(bVal);
			if (!isNaN(aNum) && !isNaN(bNum)) {
				return direction === 'asc' ? aNum - bNum : bNum - aNum;
			}

			// Handle dates
			if (aVal instanceof Date && bVal instanceof Date) {
				return direction === 'asc' ? aVal.getTime() - bVal.getTime() : bVal.getTime() - aVal.getTime();
			}

			// Handle strings (case-insensitive)
			const aStr = String(aVal).toLowerCase();
			const bStr = String(bVal).toLowerCase();

			if (direction === 'asc') {
				return aStr.localeCompare(bStr);
			} else if (direction === 'desc') {
				return bStr.localeCompare(aStr);
			}

			// If no direction specified, sort by original order
			return a._index - b._index;
		});
	}

	// Add these new functions for resize handling
	let resizing = false;
	let resizeHeader: Workers.GetTableColumnsWorkers | null = null;
	let startX = 0;
	let startWidth = 0;
	let resizeIndicatorPosition = 0;
	let showResizeIndicator = false;
	let initialIndicatorPosition = 0;

	function handleResizeStart(e: MouseEvent, header: Workers.GetTableColumnsWorkers) {
		e.stopPropagation();
		body.classList.add('resizing');
		resizing = true;
		resizeHeader = header;

		const resizeHandle = e.target as HTMLElement;
		const headerElement = resizeHandle.closest('.grid-cell');
		if (headerElement) {
			const containerRect = gridContainer.getBoundingClientRect();
			const headerRect = headerElement.getBoundingClientRect();

			// Calculate initial positions
			initialIndicatorPosition = headerRect.right - containerRect.left;
			resizeIndicatorPosition = initialIndicatorPosition;
			startX = e.clientX;
			startWidth = header.width || header._autoWidth || 100;

			// Store the header's left edge position for minimum width calculations
			const headerLeft = headerRect.left - containerRect.left;
			(resizeHandle as HTMLElement).dataset.headerLeft = headerLeft.toString();

			showResizeIndicator = true;
		}

		// Add event listeners
		window.addEventListener('mousemove', handleResizeMove);
		window.addEventListener('mouseup', handleResizeEnd);
	}

	function handleResizeMove(e: MouseEvent) {
		if (!resizing || !resizeHeader) return;
		const containerRect = gridContainer.getBoundingClientRect();
		const headerElement = document.querySelector(`[data-key="${resizeHeader.bindName}"]`);
		if (!headerElement) return;

		// Get minimum width from CSS
		const minWidth = parseFloat(window.getComputedStyle(headerElement).minWidth) || 100;
		const headerRect = headerElement.getBoundingClientRect();
		const headerLeft = headerRect.left - containerRect.left;
		const minPosition = headerLeft + minWidth;

		// Calculate new position
		const diff = e.clientX - startX;
		const newPosition = initialIndicatorPosition + diff;
		resizeIndicatorPosition = Math.max(minPosition, newPosition);
	}

	function handleResizeEnd(e: MouseEvent) {
		if (resizing && resizeHeader) {
			const widthDiff = resizeIndicatorPosition - initialIndicatorPosition;
			const newWidth = startWidth + widthDiff;

			resizeHeader.width = newWidth;
			resizeHeader._autoWidth = undefined; // Clear auto width
			headerItems = [...headerItems]; // Trigger reactivity
		}

		// Clean up
		showResizeIndicator = false;
		resizing = false;
		resizeHeader = null;
		window.removeEventListener('mousemove', handleResizeMove);
		window.removeEventListener('mouseup', handleResizeEnd);
		body?.classList.remove('resizing');
	}

	// Add these new variables for drag and drop
	let draggedHeader: Workers.GetTableColumnsWorkers | null = null;
	let dragOverHeader: Workers.GetTableColumnsWorkers | null = null;
	let isDragging = false;

	function handleDragStart(e: DragEvent, header: Workers.GetTableColumnsWorkers) {
		if (!e.dataTransfer) return;
		body?.classList.add('resizing');
		// Prevent drag if we're trying to resize
		if ((e.target as HTMLElement).classList.contains('resize-handle')) {
			e.preventDefault();
			return;
		}

		draggedHeader = header;
		isDragging = true;
		e.dataTransfer.effectAllowed = 'move';

		// Add dragging class to header for styling
		const headerEl = e.target as HTMLElement;
		headerEl.classList.add('dragging');
	}

	function handleDragOver(e: DragEvent, header: Workers.GetTableColumnsWorkers) {
		if (!draggedHeader || draggedHeader === header) return;
		const t = e.target as HTMLElement;
		const cell = t.closest('.grid-cell');
		cell?.classList.add('drag-over');
		const headerCellTexts = document.querySelectorAll('.headerCellText');
		headerCellTexts.forEach((headerCellText) => headerCellText.classList.remove('dragging'));
		e.preventDefault();
		dragOverHeader = header;
	}

	function handleDragEnd(e: DragEvent) {
		const headerCellTexts = document.querySelectorAll('.headerCellText');
		headerCellTexts.forEach((headerCellText) => {
			headerCellText.classList.remove('dragging');
			headerCellText.closest('.grid-cell')?.classList.remove('drag-over');
		});
		body?.classList.remove('resizing');
		if (!draggedHeader || !dragOverHeader) {
			isDragging = false;
			draggedHeader = null;
			dragOverHeader = null;
			return;
		}

		// Determine if we're working with pinned or unpinned headers
		const sourceArray = draggedHeader.frozen ? pinnedHeaders : unpinnedHeaders;
		const targetArray = dragOverHeader.frozen ? pinnedHeaders : unpinnedHeaders;

		// Get indices
		const fromIndex = sourceArray.indexOf(draggedHeader);
		const toIndex = targetArray.indexOf(dragOverHeader);

		// Remove from source array
		sourceArray.splice(fromIndex, 1);

		// Add to target array
		targetArray.splice(toIndex, 0, draggedHeader);

		// Update frozen status if moving between pinned/unpinned
		if (sourceArray !== targetArray) {
			draggedHeader.frozen = dragOverHeader.frozen;
		}

		// Update headerItems to reflect the new order
		headerItems = [...pinnedHeaders, ...unpinnedHeaders];
		console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsWorkersGrid.svelte:272 headerItems', 'color: #007acc;', headerItems);

		// Reset drag state
		isDragging = false;
		draggedHeader = null;
		dragOverHeader = null;
	}

	function handleDragLeave(e: DragEvent, header: Workers.GetTableColumnsWorkers) {
		if (dragOverHeader === header) {
			dragOverHeader = null;
		}
		const t = e.target as HTMLElement;
		const cell = t.closest('.grid-cell');
		cell?.classList.remove('drag-over');
	}

	// function handleHeaderClick(e: MouseEvent, header: Workers.GetTableColumnsWorkers) {
	// 	// Don't sort if clicking the resize handle
	// 	if ((e.target as HTMLElement).classList.contains('resize-handle')) {
	// 		return;
	// 	}
	// 	toggleSort(header, e);
	// }

	const handleRowClick = (node: Event, index: number) => {
		let s = isSelectingText ?? false;
		setTimeout(() => {
			if (window && window.getSelection()?.toString()) {
				s = true;
			}
			// ignore if double click
			console.log('%csrclibcomponentsBackofficeNFTMinersDashboardelementsWorkersGrid.svelte:285 s', 'color: #007acc;', s);
			if (node.type === 'click' && !s && protectGenericClickableElements(node)) {
				dispatch('rowClick', index);
			}
		}, 200);
	};

	const handleSelectingText = (node: Event) => {
		const selection = window.getSelection();
		isSelectingText = (selection && selection.toString().length > 0) || false;
		return isSelectingText;
	};
</script>

<div bind:this={gridContainer} id="bbGridMin" class="grid-container {tableClassName}" tabindex="0" tabIndex={0} role="grid">
	{#if showResizeIndicator}
		<div class="resize-indicator" style="left: {resizeIndicatorPosition}px; height: {gridContainer?.scrollHeight}px;" />
	{/if}
	{#if isMounted && items.length}
		<VirtualList2 {items} {itemHeight} height="100%">
			<div slot="header" bind:this={gridHeader} class="grid-header {headerClassName}">
				<div class="pinned-columns">
					<div class="grid-tick ns d-flex align-items-center justify-content-center">
						<Checkbox size="sm" on:change={() => handleCheckboxClickAll()} />
					</div>
					<div class="grid-lock ns d-flex align-items-center justify-content-center"></div>
					{#each pinnedHeaders as header (header.bindName)}
						{#if header.visible}
							<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
								<div
									class="headerCellText flex-1"
									draggable="true"
									on:dragstart={(e) => handleDragStart(e, header)}
									on:dragover={(e) => handleDragOver(e, header)}
									on:dragleave={(e) => handleDragLeave(e, header)}
									on:dragend={handleDragEnd}
									role="cell"
									tabindex="0"
								>
									{header.displayName}
								</div>
								<div class="header-actions">
									<span class="cursor-pointer">
										<Context items={headerContextItems(header)} size="xxs" icon="arrow-down" iconSize={10} itemsIconSize={12} className="bg-transparent p-0" kind="transparent" />
									</span>
								</div>
								<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
							</div>
						{/if}
					{/each}
				</div>
				<div class="unpinned-columns">
					{#each unpinnedHeaders as header (header.bindName)}
						{#if header.visible}
							<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
								<div
									class="headerCellText flex-1"
									draggable="true"
									on:dragstart={(e) => handleDragStart(e, header)}
									on:dragover={(e) => handleDragOver(e, header)}
									on:dragleave={(e) => handleDragLeave(e, header)}
									on:dragend={handleDragEnd}
									role="cell"
									tabindex="0"
								>
									{header.displayName}
								</div>
								<div class="header-actions">
									<span class="cursor-pointer">
										<Context items={headerContextItems(header)} size="xxs" icon="arrow-down" iconSize={10} itemsIconSize={12} className="bg-transparent" kind="transparent" />
									</span>
								</div>
								<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
							</div>
						{/if}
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
				class:rowActive={activeRowAssetID === items[index].id}
				on:mouseenter={() => (hoverIndex = index)}
				on:mouseleave={() => (hoverIndex = -1)}
				on:click={(e) => handleRowClick(e, index)}
				on:keyup={(e) => handleRowClick(e, index)}
				role="cell"
				tabindex={0}
			>
				<div class="pinned-columns">
					<div class="grid-tick ns">
						{#if hoverIndex === index || items[index]['checked']}
							<Checkbox
								size="sm"
								checked={items[index]['checked']}
								on:change={() => {
									items[index]['checked'] = !items[index]['checked'];
									handleCheckboxClick(index, items[index]['checked'] ?? false);
									// items = [...items];
								}}
							/>
						{:else}
							<span class="text-muted-light fs90">{index + 1}</span>
						{/if}
					</div>
					<div class="grid-lock ns">
						<span class="text-muted-light fs90"><SvgIcon size={10} class={items[index]?.lock?.LockBy ? 'text-warning' : ''} icon={items[index]?.lock?.LockBy ? 'lock' : 'unlock-alt'} /></span>
					</div>
					{#each pinnedHeaders as header (header.bindName)}
						{#if header.visible}
							<div data-key={header.bindName} class:data-icon-only={header.format === '~icon~'} class="grid-cell" style="width: {header.width || header._autoWidth || 100}px;" role="cell" tabindex="0">
								<WorkersGridCellItem {header} item={items[index]} />
							</div>
						{/if}
					{/each}
				</div>
				<div class="unpinned-columns">
					{#each unpinnedHeaders as header (header.bindName)}
						{#if header.visible}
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
						{/if}
					{/each}
				</div>
			</div>

			<!-- <div slot="item" let:items let:index>
				Item {index}
			</div> -->
		</VirtualList2>

		<!-- <VirtualList2 width="100%" height="100%" itemCount={items.length} itemSize={itemHeight}>
			<div slot="header" bind:this={gridHeader} class="grid-header {headerClassName}">
				<div class="pinned-columns">
					<div class="grid-tick ns d-flex align-items-center justify-content-center">
						<Checkbox size="sm" />
					</div>
					<div class="grid-lock ns d-flex align-items-center justify-content-center"></div>
					{#each pinnedHeaders as header (header.bindName)}
						<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
							<div
								class="headerCellText flex-1"
								draggable="true"
								on:dragstart={(e) => handleDragStart(e, header)}
								on:dragover={(e) => handleDragOver(e, header)}
								on:dragleave={(e) => handleDragLeave(e, header)}
								on:dragend={handleDragEnd}
							>
								{header.displayName}
							</div>
							<div class="header-actions" on:click={(e) => handleHeaderClick(e, header)}>
								<span class="cursor-pointer">
									<SvgIcon
										className="text-muted-light"
										size={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 11 : 11) : 8}
										icon={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
										class={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'text-primary' : 'text-primary') : 'text-muted-light'}
									/>
								</span>
							</div>
							<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
						</div>
					{/each}
				</div>
				<div class="unpinned-columns">
					{#each unpinnedHeaders as header (header.bindName)}
						<div class="grid-cell" class:data-icon-only={header.format === '~icon~'} style="width: {header.width || header._autoWidth || 100}px;">
							<div
								class="headerCellText flex-1"
								draggable="true"
								on:dragstart={(e) => handleDragStart(e, header)}
								on:dragover={(e) => handleDragOver(e, header)}
								on:dragleave={(e) => handleDragLeave(e, header)}
								on:dragend={handleDragEnd}
							>
								{header.displayName}
							</div>
							<div class="header-actions" on:click={(e) => handleHeaderClick(e, header)}>
								<span class="cursor-pointer">
									<SvgIcon
										className="text-muted-light"
										size={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 11 : 11) : 8}
										icon={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
										class={sortState.key === header.bindName ? (sortState.direction === 'asc' ? 'text-primary' : 'text-primary') : 'text-muted-light'}
									/>
								</span>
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
							{#if Array.isArray(items[index].tags) && items[index].tags.length}
								<div class="cell-tags">
									{#each items[index].tags as tag}
										<span class="dn-i">{tag.tag}</span>
									{/each}
								</div>
							{/if}
						</div>
					{/each}
				</div>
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
		</VirtualList2> -->
	{:else if !items.length && isMounted}
		<span class="w100 db text-center t-6">No data found</span>
	{:else}
		<div class="d-flex flex-column gap-2">
			<ActivityLoader />
		</div>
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
		height: 100%;
		border-right: 1px solid var(--border-color);
		border-bottom: 1px solid var(--border-color);
		margin-bottom: 0;
	}
	.grid-header {
		display: flex;
		position: sticky;
		top: 0;
		background: var(--bg-frame);
		z-index: 2;
		min-width: 100%;
		border-bottom: 1px solid var(--border-color);
		border-top: 1px solid var(--border-color);
		width: fit-content;
		font-size: 0.7rem;
		font-weight: 600;
		color: #656f7d;
		height: 34px;
	}
	.grid-header .grid-cell {
		background: var(--bg-frame);
		min-width: 100px;
	}
	.grid-header .grid-cell.data-icon-only {
		min-width: 65px;
	}
	.grid-header .grid-cell > div {
		padding: 2px 4px;
		font-size: 0.72rem;
	}
	.grid-header .grid-tick,
	.grid-header .grid-lock {
		background: var(--bg-frame);
	}
	.pinned-columns,
	.unpinned-columns {
		display: flex;
		overflow-x: visible;
	}
	.pinned-columns {
		position: sticky;
		left: 0;
		z-index: 3;
	}
	.unpinned-columns {
		overflow-x: visible;
		flex: 1;
	}
	.grid-row {
		display: flex;
		min-width: 100%;
		width: fit-content;
		border-bottom: 1px solid var(--border-color);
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
		/* border-right: 1px solid var(--border-color); */
		background: var(--bg-frame);
		min-width: 100px;
		position: relative;
	}
	.pinned-columns .grid-cell:last-of-type {
		border-right: 2px solid var(--border-color);
	}
	.grid-cell.data-icon-only {
		min-width: 65px;
	}

	.grid-tick {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 30px;
		font-size: 11px;
		line-height: 12px;
		background: var(--bg-frame);
	}

	.grid-lock {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 20px;
		font-size: 11px;
		line-height: 12px;
		background: var(--bg-frame);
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
		:global(
				#bbGridMin .grid-row.hover,
				#bbGridMin .grid-row.hover .grid-cell,
				#bbGridMin .grid-row.hover .grid-tick,
				#bbGridMin .grid-row.hover .grid-lock,
				#bbGridMin .grid-row.rowActive .grid-cell,
				#bbGridMin .grid-row.rowActive .grid-tick,
				#bbGridMin .grid-row.rowActive .grid-lock
			) {
			background-color: var(--primary-light); /* f0f2ff*/
		}
		:global(#bbGridMin .grid-row.rowActive .grid-cell, #bbGridMin .grid-row.rowActive .grid-tick, #bbGridMin .grid-row.rowActive .grid-lock) {
			border-top: 1px solid var(--primary-light-border); /* rgba(53, 53, 134, 0.267) */
			border-bottom: 1px solid var(--primary-light-border); /* rgba(53, 53, 134, 0.267) */
		}

		.grid-header:hover .grid-cell {
			outline: 1px solid var(--border-color);
		}
	}

	:global(#bbGridMin .scrollbar-track-x) {
		position: fixed !important;
		bottom: 0 !important;
		left: var(--left) !important;
		width: var(--width) !important;
		background: var(--bg-frame) !important;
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
		padding: 0 !important;
		margin-left: auto;
		margin-right: 2px;
		cursor: pointer;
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
		z-index: 2;
	}

	.resize-handle:hover {
		background-color: #2196f3;
	}

	/* Add cursor styles for resizing state */
	:global(body.resizing) {
		cursor: col-resize;
		user-select: none !important;
	}

	/* Prevent text selection while resizing */
	.grid-container {
	}

	.headerCellText {
		cursor: grab;
	}

	.grid-cell.dragging {
		opacity: 0.5;
		cursor: grabbing;
	}

	.grid-cell.drag-over {
		border-left: 2px solid #2196f3;
	}

	.resize-handle {
		cursor: col-resize;
	}

	/* Override cursor for resize handle */
	.grid-cell:hover .resize-handle {
		cursor: col-resize;
	}

	/* Override cursor for resize handle */
	.resize-handle {
		cursor: col-resize !important; /* Use !important to ensure it takes precedence */
	}

	/* Ensure resize handle area doesn't show grab cursor */
	.grid-header .grid-cell:hover .resize-handle {
		cursor: col-resize !important;
	}

	.grid-cell.dragging {
		opacity: 0.5;
		cursor: grabbing !important;
	}

	.headerCellText {
		cursor: grab;
		padding: 2px 4px;
	}

	.headerCellText.dragging {
		opacity: 0.5;
		cursor: grabbing !important;
	}

	/* Remove duplicate cursor styles */
	.grid-cell {
		position: relative;
		/* remove cursor styles from here */
	}

	.resize-handle {
		position: absolute;
		right: 0;
		top: 0;
		bottom: 0;
		width: 4px;
		cursor: col-resize !important;
		transition: background-color 0.2s;
		padding: 0 !important;
	}

	.resize-handle:hover {
		background-color: #2196f3;
	}

	/* Clean up duplicate styles */
	.grid-cell.drag-over {
		border-left: 2px solid #2196f3;
	}

	:global(body.resizing) {
		cursor: col-resize;
		user-select: none;
	}

	:global(.resize-indicator) {
		position: absolute;
		width: 2px;
		background-color: #2196f3;
		box-shadow: 0 0 4px rgba(33, 150, 243, 0.5);
		z-index: 1000;
		pointer-events: none;
		height: 100% !important;
		top: 0;
		bottom: 0;
	}

	:global(.resize-indicator::after) {
		content: '';
		position: absolute;
		top: 50%;
		left: 50%;
		transform: translate(-50%, -50%);
		width: 8px;
		height: 24px;
		background-color: #2196f3;
		border-radius: 4px;
	}

	/* Remove duplicate resize-handle styles and keep only this one */
	:global(.resize-handle) {
		position: absolute;
		right: 0;
		top: 0;
		bottom: 0;
		width: 4px;
		cursor: col-resize !important;
		transition: background-color 0.2s;
		padding: 0 !important;
		z-index: 2;
	}

	:global(.resize-handle:hover) {
		background-color: rgba(33, 150, 243, 0.3);
	}
</style>
