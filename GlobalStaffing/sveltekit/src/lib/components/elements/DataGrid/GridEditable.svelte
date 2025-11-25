<script context="module" lang="ts">
	export type Header = {
		key: string;
		text: string;
		pinned: boolean;
		visible: boolean;
		width?: number | string;
		class?: string;
	};
</script>

<script lang="ts">
	import VirtualList from 'svelte-tiny-virtual-list';
	import { Checkbox, SvgIcon } from '$lib/services/elements';
	import { hoverElement } from '$lib/services/utilities/general';
	import { onMount, onDestroy } from 'svelte';
	import { device } from '$lib/services/utilities/general';
	import { route } from '$lib/services/utilities/stores';
	import { createEventDispatcher } from 'svelte';

	type T = $$Generic;

	export let items: Array<T>;
	export let headerItems: Array<Header>;
	export let itemHeight = 33;
	export let expandedItemHeight = 300;
	export let containerHeight = 800;
	// export let gutter: 1 | 2 | 3 | 4 | 5 = 5;
	export let tableClassName = '';
	export let headerClassName = '';

	const dispatch = createEventDispatcher();

	$: pinnedHeaders = headerItems.filter((header) => header.pinned);
	$: unpinnedHeaders = headerItems.filter((header) => !header.pinned);
	$: hoverIndex = -1;
	$: gridHeight = containerHeight;
	$: focusedCell = { row: -1, cellKey: '' };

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
		// gridWidth = gridHeader.clientWidth;
		setGridHeight();
		gridClickEventsRegister();
		window.addEventListener('keydown', handleKeyDown);
		window.addEventListener('keyup', handleKeyUp);
	});

	onDestroy(() => {
		$route.allowScroll = true;
		window.removeEventListener('keydown', handleKeyDown);
		window.removeEventListener('keyup', handleKeyUp);
	});

	const setGridHeight = () => {
		// gridHeight = 100;
		// const panelContent = document.querySelector('#bbGridMin') as HTMLElement;
		// gridHeight = panelContent.clientHeight - gridHeader.clientHeight - 25;
	};
	function togglePin(header: Header) {
		header.pinned = !header.pinned;
		// Trigger reactivity by reassigning the array
		headerItems = [...headerItems];
	}
	$: editTarget = { row: -1, cellKey: '' };
	const gridClickEventsRegister = () => {
		const handleDocumentClick = (e: MouseEvent) => {
			const target = e.target as HTMLElement;
			const target_row = target.closest('.grid-row') as HTMLElement;
			const target_cell = target.closest('.grid-cell') as HTMLElement;

			if (target_row && target_cell) {
				focusCell(Number(target_row?.dataset.index) ?? -1, target_cell?.dataset.key ?? '');
			} else {
				// Clear both edit mode and highlight when clicking outside
				editTarget = { row: -1, cellKey: '' };
				focusedCell = { row: -1, cellKey: '' };
			}
		};

		document.addEventListener('click', handleDocumentClick);

		return {
			destroy: () => {
				document.removeEventListener('click', handleDocumentClick);
			}
		};
	};
	const focusCell = (rowIndex: number, cellKey: string) => {
		editTarget = { row: rowIndex, cellKey };
		focusedCell = { row: rowIndex, cellKey };
		setTimeout(() => {
			const cell = document.querySelector(`.grid-row[data-index="${rowIndex}"] .grid-cell[data-key="${cellKey}"] input`);
			if (cell) {
				(cell as HTMLInputElement).focus();
				(cell as HTMLInputElement).select();
			}
		});
	};
	const handleKeyboardNavigation = (e: KeyboardEvent, currentRow: number, currentCellKey: string) => {
		if (e.key === 'Tab') {
			e.preventDefault();
			const allHeaders = [...pinnedHeaders, ...unpinnedHeaders];
			const currentCellIndex = allHeaders.findIndex((h) => h.key === currentCellKey);
			let nextRow = currentRow;
			let nextCellIndex = currentCellIndex + (e.shiftKey ? -1 : 1);

			if (nextCellIndex >= allHeaders.length) {
				nextRow++;
				nextCellIndex = 0;
			} else if (nextCellIndex < 0) {
				nextRow--;
				nextCellIndex = allHeaders.length - 1;
			}

			if (nextRow >= 0 && nextRow < items.length) {
				focusCell(nextRow, allHeaders[nextCellIndex].key);
			}
		}
	};
	let scrollBar: any;
	const createScrollBar = (node: HTMLElement) => {
		if ($device.desktop || $device.deviceSizeID === 2) {
			import('smooth-scrollbar').then((module) => {
				module.default.attachStyle();
				scrollBar = new module.default(node, {
					alwaysShowTracks: true,
					continuousScrolling: true,
					plugins: {
						horizontalScroll: {
							events: [/wheel/]
						}
					}
				});

				// Add horizontal scroll with shift + wheel
				node.addEventListener(
					'wheel',
					(e: WheelEvent) => {
						if (e.shiftKey) {
							e.preventDefault();
							const delta = Math.abs(e.deltaY) * (e.deltaY > 0 ? 0.5 : -0.5);
							scrollBar.scrollLeft += delta;
						}
					},
					{ passive: false }
				);
			});
		}

		return {
			destroy() {
				if (scrollBar) {
					node.removeEventListener('wheel', () => {});
					scrollBar.destroy();
				}
			}
		};
	};
	function handleScrollPosition(node: HTMLElement) {
		const checkPosition = () => {
			const rect = node.getBoundingClientRect();
			const bottomReached = rect.bottom <= window.innerHeight;
			node.classList.toggle('scrollbar-at-bottom', bottomReached);
		};

		window.addEventListener('scroll', checkPosition);
		window.addEventListener('resize', checkPosition);

		// Initial check
		checkPosition();

		return {
			destroy() {
				window.removeEventListener('scroll', checkPosition);
				window.removeEventListener('resize', checkPosition);
			}
		};
	}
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

	// Add this function to handle grid-level keyboard events
	const handleGridKeydown = (e: KeyboardEvent) => {
		// Handle arrow keys only if not in an input field
		if (['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.key) && !(e.target instanceof HTMLInputElement)) {
			e.preventDefault();
			e.stopPropagation();

			const allHeaders = [...pinnedHeaders, ...unpinnedHeaders];
			const currentCellIndex = allHeaders.findIndex((h) => h.key === focusedCell.cellKey);
			let nextRow = focusedCell.row === -1 ? 0 : focusedCell.row;
			let nextCellIndex = currentCellIndex === -1 ? 0 : currentCellIndex;

			switch (e.key) {
				case 'ArrowUp':
					nextRow = Math.max(0, nextRow - 1);
					break;
				case 'ArrowDown':
					nextRow = Math.min(items.length - 1, nextRow + 1);
					break;
				case 'ArrowLeft':
					nextCellIndex = Math.max(0, nextCellIndex - 1);
					break;
				case 'ArrowRight':
					nextCellIndex = Math.min(allHeaders.length - 1, nextCellIndex + 1);
					break;
			}

			focusedCell = {
				row: nextRow,
				cellKey: allHeaders[nextCellIndex].key
			};

			// Ensure the focused cell is visible
			ensureCellVisibility(nextRow, allHeaders[nextCellIndex].key);
		} else if (e.key === 'Enter' && focusedCell.row !== -1 && focusedCell.cellKey !== '') {
			e.preventDefault();
			e.stopPropagation();

			if (editTarget.row === -1) {
				// Enter edit mode and focus the cell
				editTarget = { row: focusedCell.row, cellKey: focusedCell.cellKey };
				focusCell(focusedCell.row, focusedCell.cellKey);
			} else {
				// Exit edit mode but maintain focus
				editTarget = { row: -1, cellKey: '' };
				setTimeout(() => {
					gridContainer.focus();
				});
			}
		} else if (e.key === 'Escape') {
			e.preventDefault();
			e.stopPropagation();

			if (editTarget.row !== -1) {
				// Exit edit mode but maintain highlight
				editTarget = { row: -1, cellKey: '' };
				setTimeout(() => {
					gridContainer.focus();
				});
			} else {
				// Clear highlight
				focusedCell = { row: -1, cellKey: '' };
			}
		}
	};

	const ensureCellVisibility = (rowIndex: number, cellKey: string) => {
		const gridContainer = document.querySelector('.virtual-list-wrapper');
		const cell = document.querySelector(`.grid-row[data-index="${rowIndex}"] .grid-cell[data-key="${cellKey}"]`);

		if (gridContainer && cell) {
			const containerRect = gridContainer.getBoundingClientRect();
			const cellRect = cell.getBoundingClientRect();

			if (cellRect.top < containerRect.top) {
				// Scroll up
				gridContainer.scrollTop -= containerRect.top - cellRect.top + 100;
			} else if (cellRect.bottom > containerRect.bottom) {
				// Scroll down
				gridContainer.scrollTop += cellRect.bottom - containerRect.bottom - 100;
			}

			if (cellRect.left < containerRect.left) {
				// Scroll left
				gridContainer.scrollLeft -= containerRect.left - cellRect.left + 100;
			} else if (cellRect.right > containerRect.right) {
				// Scroll right
				gridContainer.scrollLeft += cellRect.right - containerRect.right - 100;
			}
		}
	};

	// Add sort state tracking
	type SortDirection = 'asc' | 'desc' | null;
	let sortState: { key: string; direction: SortDirection } = { key: '', direction: null };

	function toggleSort(header: Header) {
		if (sortState.key === header.key) {
			// Toggle direction
			sortState.direction = sortState.direction === 'asc' ? 'desc' : 'asc';
		} else {
			// New column, start with ascending
			sortState = { key: header.key, direction: 'asc' };
		}

		// Sort the items
		items = [...items].sort((a, b) => {
			if (sortState.direction === 'asc') {
				return a[header.key] > b[header.key] ? 1 : -1;
			} else {
				return a[header.key] < b[header.key] ? 1 : -1;
			}
		});
	}
</script>

<div bind:this={gridContainer} id="bbGridMin" class="grid-container {tableClassName}" tabindex="0" on:keydown={(e) => e.key === 'Enter' && handleGridKeydown(e)} tabIndex={0} role="grid">
	<!-- Header Row -->

	<!-- Virtualized Body -->
	<VirtualList width="100%" height="99%" {items} itemCount={items.length} itemSize={itemHeight} expandItemSize={expandedItemHeight} mode="div">
		<div slot="header" bind:this={gridHeader} class="grid-header {headerClassName}">
			<!-- Pinned Headers -->
			<div class="pinned-columns">
				<div class="grid-tick ns d-flex align-items-center justify-content-center">
					<Checkbox size="sm" />
				</div>
				{#each pinnedHeaders as header (header.key)}
					<div class="grid-cell {header.class}" style="width: {header.width}px;">
						<div>
							{header.text}
						</div>
						<div class="header-actions">
							<span class="cursor-pointer" on:click={() => toggleSort(header)}>
								<SvgIcon
									className="text-muted-light"
									size={sortState.key === header.key ? (sortState.direction === 'asc' ? 11 : 11) : 8}
									icon={sortState.key === header.key ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
									class={sortState.key === header.key ? (sortState.direction === 'asc' ? 'text-primary' : 'text-primary') : 'text-muted-light'}
								/>
							</span>
							<span class="cursor-pointer" on:click={() => togglePin(header)}>
								<SvgIcon className="text-primary" size={20} icon="pin-set" />
							</span>
						</div>
					</div>
				{/each}
			</div>
			<!-- Unpinned Headers -->
			<div class="unpinned-columns">
				{#each unpinnedHeaders as header (header.key)}
					<div class="grid-cell {header.class}" style="width: {header.width}px;">
						<div>
							{header.text}
						</div>
						<div class="header-actions">
							<span class="cursor-pointer" on:click={() => toggleSort(header)}>
								<SvgIcon
									className="text-muted-light"
									size={sortState.key === header.key ? (sortState.direction === 'asc' ? 11 : 11) : 8}
									icon={sortState.key === header.key ? (sortState.direction === 'asc' ? 'sort-amount-asc' : 'sort-amount-desc') : 'sort'}
								/>
							</span>
							<span class="cursor-pointer" on:click={() => togglePin(header)}>
								<SvgIcon className="text-muted-light" size={20} icon="pin-set" />
							</span>
						</div>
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
				{#each pinnedHeaders as header (header.key)}
					<div
						data-key={header.key}
						class="grid-cell {header.class} {focusedCell.row === index && focusedCell.cellKey === header.key ? 'focused' : ''}"
						style="width: {header.width}px;"
						role="cell"
						tabindex="0"
						on:keydown={(e) => e.key === 'Enter' && handleKeyboardNavigation(e, index, header.key)}
					>
						{#if editTarget.row === index && editTarget.cellKey === header.key}
							<input class="editCellInput form-control" bind:value={items[index][header.key]} on:keydown={(e) => handleKeyboardNavigation(e, index, header.key)} />
						{:else}
							<div>
								{items[index][header.key]}
							</div>
						{/if}
					</div>
				{/each}
			</div>
			<!-- Unpinned Columns -->
			<div class="unpinned-columns">
				{#each unpinnedHeaders as header (header.key)}
					<div
						data-key={header.key}
						class="grid-cell {header.class} {focusedCell.row === index && focusedCell.cellKey === header.key ? 'focused' : ''}"
						style="width: {header.width}px;"
						role="cell"
						tabindex="0"
						on:keydown={(e) => e.key === 'Enter' && handleKeyboardNavigation(e, index, header.key)}
					>
						{#if editTarget.row === index && editTarget.cellKey === header.key}
							<input class="editCellInput form-control" bind:value={items[index][header.key]} on:keydown={(e) => e.key === 'Enter' && handleKeyboardNavigation(e, index, header.key)} />
						{:else}
							<div>
								{items[index][header.key]}
							</div>
						{/if}
					</div>
				{/each}
			</div>
		</div>
	</VirtualList>
</div>

<style>
	.grid-container {
		position: sticky;
		overflow: hidden;
		overflow-x: auto;
		min-width: 0;
		height: -webkit-fill-available !important;
		border-right: 1px solid #e8eaed;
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
		background: #f7f8f9;
		z-index: 2;
		min-width: 100%;
		border-bottom: 1px solid #e8eaed;
		width: fit-content;
		font-size: 0.7rem;
		text-transform: uppercase;
		font-weight: 600;
		color: #656f7d;
		height: 34px;
	}
	.grid-header .grid-cell {
		background: #f7f8f9;
	}
	.grid-header .grid-cell > div {
		padding: 2px 4px;
		font-size: 0.75rem;
	}
	.grid-header .grid-tick {
		background: #f7f8f9;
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
		align-items: safe center;
		border-right: 1px solid #e8eaed;
		background: var(--table-td-bg);
	}
	.grid-cell > div {
		padding: 2px 4px;
		font-size: 0.85rem;
	}

	.grid-tick {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 40px;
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
		:global(#bbGridMin .grid-row.hover, #bbGridMin .grid-row.hover .grid-cell, #bbGridMin .grid-row.hover .grid-tick) {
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
</style>
