<script lang="ts">
	import { validateClickableTargets } from '$services/utilities/validate';

	import { onMount, createEventDispatcher, onDestroy } from 'svelte';
	import { SvgIcon, Dropdown, CheckboxBasic } from '$lib/services/elements';
	import { device, src, assets } from '$lib/services/utilities/general';
	import { sortTable, filterTable } from '$lib/services/utilities/tablehandler';
	import { deepSearch } from '$lib/services/utilities/array';
	import { hoverElement, protectGenericClickableElements } from '$lib/services/utilities/general';
	import VirtualList from '$lib/components/elements/VirtualList.svelte';
	import Context from '$lib/components/elements/Context.svelte';
	import Checkbox from '$lib/components/elements/Checkbox.svelte';
	import GridVirtualCell from './GridVirtualCell.svelte';
	import CellContentProcessor from './CellContentProcessor.svelte';
	import VirtualList2Unframed from '../VirtualList2Unframed.svelte';
	import { viewportContentScroll } from '$lib/services/misc/window-stores/viewport-height';
	import Search from '$lib/components/elements/Search.svelte';

	type T = $$Generic;

	let randomN = Math.floor(Math.random() * 10000);
	export let id: string = 'dg-' + randomN;
	/**
	 * If Search property is true, items must be passed as a NON-REACTIVE, NON-WRITABLE. Recommended to use STRUCTUREDCLONE of the original array.
	 */
	export let items: Array<T> = [];
	export let itemsOrderKey: string = 'id';
	export let itemsOrder: Array<typeof itemsOrderKey> = [];
	export let headerItems: Array<iDataGridDynamicHeader> = [];
	export let itemHeight = 30;
	export let expandedItemHeight = 300;
	export let tableClassName = '';
	export let headerClassName = '';
	export let itemRowClassName = '';
	export let toolbarClassName = '';
	export let toolBarSearchWrapperClassName = '';
	export let showCheckboxes = true;
	export let activeRowId: number | string | null = null;
	export let idField = 'id';
	export let customCellComponent: any = null;
	export let customCellValueKey: string = 'bindName';
	export let customCellData: any = null;
	// export let checkedRows: Array<T> = [];
	export let checkedKey: string = 'checked';
	export let showActionsColumn = true;
	export let enableReordering = true;
	export let enableResizing = true;
	// export let enablePinning = true;
	export let actionsColumnWidth = 65;
	export let showGridLines = true;
	export let search: boolean = false;
	export let searchSize: 'xs' | 'sm' | 'md' | 'lg' = 'xs';
	export let rowClick: undefined | ((item: T) => void) = undefined;
	export let rowSelectable: boolean = false;
	export let overscanRows = 5;
	export let noDataMessage: string = 'No data found';

	// Internal state
	let body: HTMLElement;
	let gridContainer: HTMLElement;
	let gridHeader: HTMLElement;
	let hoverIndex = -1;
	let focusedCell = { row: -1, cellKey: '' };
	let isMounted = false;
	let lastClickedCheckbox: number | undefined = undefined;
	let shiftIsHeld = false;
	let isSelectingText = false;
	let initialLayoutComplete = false;
	let selectedItemID: number | undefined = undefined;

	$: pinnedHeaders = headerItems.filter((header) => header.pin) as iDataGridDynamicHeader[];
	$: unpinnedHeaders = headerItems.filter((header) => !header.pin) as iDataGridDynamicHeader[];

	$: if (items) {
		items.forEach((item) => {
			if (typeof item === 'object' && item) {
				item['_rowID'] = item['_rowID'] ?? Math.floor(Math.random() * 10000);
			}
		});
		// Add reactive statement to apply original indexes when items change (not during sort)
		if (items && items.length > 0 && (items[0] as any)['_originalIndex'] === undefined) {
			applyOriginalIndexes();
		}
		items.sort((a, b) => itemsOrder.indexOf(a[itemsOrderKey]) - itemsOrder.indexOf(b[itemsOrderKey]));
		searchItems = structuredClone(items);
	}

	const dispatch = createEventDispatcher();

	// Keyboard event handlers
	const handleKeyDown = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = true;
	};

	const handleKeyUp = (e: KeyboardEvent) => {
		if (e.key === 'Shift') shiftIsHeld = false;
	};

	const handleSelectingText = () => {
		const selection = window.getSelection();
		isSelectingText = (selection && selection.toString().length > 0) || false;
		return isSelectingText;
	};

	// Header management
	const handleHeaderResize = () => {
		if (!gridContainer || !isMounted) return;
		if (skipAutoWidthRecalc) return;

		const virtualListComp: HTMLElement = gridContainer.querySelector('vlh') as HTMLElement;
		let virtualListScrollbarWidth = 30;
		if (virtualListComp) {
			virtualListScrollbarWidth = gridContainer.offsetWidth - virtualListComp.offsetWidth;
			virtualListScrollbarWidth = virtualListScrollbarWidth < 30 ? virtualListScrollbarWidth : 30;
		}
		const parentRect = gridContainer.parentElement?.getBoundingClientRect();
		const parentWidth = parentRect?.width || window.innerWidth;
		const gridWidth = Math.min(parentWidth, gridContainer.clientWidth) - virtualListScrollbarWidth;
		if (gridWidth <= 0) return; // Skip if grid is not visible yet
		// Include checkbox column width and actions column width in static columns calculation
		const staticColsWidth = (showCheckboxes ? 30 : 0) + (showActionsColumn ? actionsColumnWidth : 0);

		// Get visible headers only
		const visibleHeaders = headerItems.filter((header) => header.visible !== false);

		// Get headers with explicit width
		const headerItemsWithWidth = visibleHeaders.filter((header) => header.width);

		// Calculate total width of fixed-width columns (respecting maxWidth)
		const fixedWidthTotal =
			headerItemsWithWidth.reduce((acc, header) => {
				let width = typeof header.width === 'number' ? header.width : parseInt(header.width as string, 10) || 0;
				// Apply maxWidth constraint to fixed-width columns
				if (header.maxWidth) {
					const maxW = typeof header.maxWidth === 'number' ? header.maxWidth : parseInt(header.maxWidth as string, 10);
					width = Math.min(width, maxW);
				}
				return acc + width;
			}, 0) + staticColsWidth;

		// Calculate remaining width for auto-width columns
		let remainingWidth = Math.max(0, gridWidth - fixedWidthTotal);
		const remainingHeaders = visibleHeaders.filter((header) => !header.width);

		if (remainingHeaders.length === 0) {
			// Force reactivity
			headerItems = [...headerItems];
			dispatch('headerUpdate', { headers: headerItems });
			if (isMounted) {
				ensureGridWidths();
			}
			return;
		}

		// Initialize column widths map
		const columnWidths = new Map<any, number>();
		const finalizedColumns = new Set<any>();

		// Helper to get maxWidth value
		const getMaxWidth = (header: any): number | null => {
			if (!header.maxWidth) return null;
			return typeof header.maxWidth === 'number' ? header.maxWidth : parseInt(header.maxWidth as string, 10);
		};

		// Iteratively distribute width, respecting maxWidth constraints
		const maxIterations = 100; // Safety limit
		let iterations = 0;

		while (iterations < maxIterations) {
			iterations++;
			const unfinalisedHeaders = remainingHeaders.filter((h) => !finalizedColumns.has(h));

			if (unfinalisedHeaders.length === 0) break;

			const widthPerHeader = remainingWidth / unfinalisedHeaders.length;
			let excessWidth = 0;

			for (const header of unfinalisedHeaders) {
				let calculatedWidth = Math.max(100, Math.floor(widthPerHeader));
				const maxW = getMaxWidth(header);

				if (maxW !== null && calculatedWidth > maxW) {
					calculatedWidth = maxW;
					finalizedColumns.add(header);
					excessWidth += widthPerHeader - maxW;
				}

				columnWidths.set(header, calculatedWidth);
			}

			// If no excess width, we're done
			if (Math.abs(excessWidth) < 0.01) break;

			// Redistribute excess width
			remainingWidth = Math.floor(excessWidth);
		}

		// Apply calculated widths to headers
		remainingHeaders.forEach((header) => {
			header._autoWidth = columnWidths.get(header) || 100;
		});

		// Verify total width matches gridWidth (adjust if needed due to rounding)
		const totalCalculatedWidth = fixedWidthTotal + remainingHeaders.reduce((sum, header) => sum + (header._autoWidth || 100), 0);
		const widthDifference = gridWidth - totalCalculatedWidth;

		// Distribute any rounding difference to unfinalized columns
		if (Math.abs(widthDifference) > 0 && widthDifference !== 0) {
			const adjustableHeaders = remainingHeaders.filter((h) => {
				const maxW = getMaxWidth(h);
				if (maxW === null) return true;
				return (h._autoWidth || 100) < maxW;
			});

			if (adjustableHeaders.length > 0) {
				const adjustment = Math.floor(widthDifference / adjustableHeaders.length);
				const remainder = widthDifference % adjustableHeaders.length;

				adjustableHeaders.forEach((header, index) => {
					const maxW = getMaxWidth(header);
					const currentWidth = header._autoWidth || 100;
					let newWidth = currentWidth + adjustment + (index === 0 ? remainder : 0);

					if (maxW !== null) {
						newWidth = Math.min(newWidth, maxW);
					}

					header._autoWidth = Math.max(100, newWidth);
				});
			}
		}

		// Force reactivity
		headerItems = [...headerItems];
		dispatch('headerUpdate', { headers: headerItems });

		// Trigger a redraw to ensure alignment
		if (isMounted) {
			ensureGridWidths();
		}
	};

	// Function to ensure all grid elements have proper widths
	function ensureGridWidths() {
		setTimeout(() => {
			if (gridContainer) {
				// Force a reflow
				const width = gridContainer.offsetWidth;
				gridContainer.style.width = width + 'px';
				requestAnimationFrame(() => {
					if (gridContainer) {
						gridContainer.style.width = '';
					}
					syncGridLayout();
				});
			}
		}, 0);
	}

	// Window resize handling with additional optimization
	let resizeTimeout: NodeJS.Timeout | undefined;
	const handleHeaderResizeCaller = () => {
		clearTimeout(resizeTimeout);
		resizeTimeout = setTimeout(() => {
			if (gridContainer && document.body.contains(gridContainer)) {
				const autoHeaders = headerItems.filter((h) => !h.width);
				autoHeaders.forEach((h) => (h._autoWidth = 100));
				headerItems = [...headerItems];
				requestAnimationFrame(() => {
					void gridContainer.offsetWidth;
					handleHeaderResize();
				});
			}
		}, 10);
	};

	// Add a ResizeObserver to handle container size changes
	let resizeObserver: ResizeObserver | undefined;
	onMount(() => {
		body = document.body;
		// Apply original indexes when component mounts
		applyOriginalIndexes();

		// Initial load with a short timeout for basic layout
		setTimeout(() => {
			handleHeaderResize();
		}, 0);

		// Secondary load with longer timeout to ensure DOM is fully rendered
		setTimeout(() => {
			handleHeaderResize();
			syncGridLayout();

			// Force a third calculation after component has fully rendered
			setTimeout(() => {
				handleHeaderResize();
				ensureInitialWidths();
				initialLayoutComplete = true;
			}, 300);
		}, 150);

		isMounted = true;

		document.addEventListener('keydown', handleKeyDown);
		document.addEventListener('keyup', handleKeyUp);
		document.addEventListener('selectionchange', handleSelectingText);
		itemsOrder = items.map((item) => item[itemsOrderKey]);

		if (typeof ResizeObserver !== 'undefined' && gridContainer) {
			resizeObserver = new ResizeObserver(() => {
				handleHeaderResizeCaller();
				syncGridLayout(); // Sync after resize
			});
			resizeObserver.observe(gridContainer);
		}
	});

	onDestroy(() => {
		document.removeEventListener('keydown', handleKeyDown);
		document.removeEventListener('keyup', handleKeyUp);
		document.removeEventListener('selectionchange', handleSelectingText);

		// Clean up ResizeObserver
		if (resizeObserver) {
			resizeObserver.disconnect();
		}
	});

	// Add function to refresh layout from outside
	function refreshLayout() {
		handleHeaderResize();
		setTimeout(() => {
			syncGridLayout();
			ensureInitialWidths(); // Add this to force width recalculation
		}, 10); // Allow time for the DOM to update
	}

	// Header operations
	function toggleVisible(header: iDataGridDynamicHeader) {
		header.visible = !header.visible;
		headerItems = [...headerItems];
		dispatch('headerUpdate', { headers: headerItems });
	}

	function togglePin(header: iDataGridDynamicHeader) {
		header.pin = !header.pin;
		headerItems = [...headerItems];
		dispatch('headerUpdate', { headers: headerItems });
	}

	function handleSort(header: iDataGridDynamicHeader) {
		if (!header.sortable) return;
		let direction: 'asc' | 'desc' | 'clear' = 'desc';
		if (header._sort === 0 || header._sort === undefined) {
			direction = 'desc';
		} else if (header._sort === 2) {
			direction = 'asc';
		} else if (header._sort === 1) {
			direction = 'clear';
		} else {
			direction = 'clear';
		}
		toggleSort(header, direction);
	}

	function toggleSort(header: iDataGridDynamicHeader, direction?: 'asc' | 'desc' | 'clear') {
		// Use _sort property directly
		if (header._sort === undefined) {
			header._sort = 0;
		}

		// Determine the new sort state
		let newSortState: number;
		if (direction === 'asc') {
			newSortState = 1;
		} else if (direction === 'desc') {
			newSortState = 2;
		} else if (direction === 'clear') {
			newSortState = 0;
		} else {
			// Toggle between states if no direction provided
			newSortState = header._sort === 1 ? 2 : header._sort === 2 ? 0 : 1;
		}

		// Set the new sort state
		header._sort = newSortState;

		// Clear other sorts
		headerItems.forEach((h) => {
			if (h !== header) h._sort = 0;
		});

		headerItems = [...headerItems];

		// If clearing sort, restore original order using _originalIndex
		if (newSortState === 0) {
			items = [...items].sort((a, b) => {
				const aIndex = a['_originalIndex'] !== undefined ? a['_originalIndex'] : 0;
				const bIndex = b['_originalIndex'] !== undefined ? b['_originalIndex'] : 0;
				return aIndex - bIndex;
			});
		}
		// Otherwise, sort by the specified column
		else if (header.id != null) {
			const sortDirection = header._sort === 1 ? 'asc' : 'desc';
			const headerId = header.id.toString();

			// Create a new sorted array
			items = [...items].sort((a, b) => {
				let aValue = a;
				let bValue = b;

				// Handle nested properties using the header.id path
				const path = headerId.split('.');
				for (const key of path) {
					aValue = aValue && typeof aValue === 'object' ? aValue[key] : null;
					bValue = bValue && typeof bValue === 'object' ? bValue[key] : null;
				}

				// Handle different value types
				if (aValue === null || aValue === undefined) return sortDirection === 'asc' ? -1 : 1;
				if (bValue === null || bValue === undefined) return sortDirection === 'asc' ? 1 : -1;

				// Compare dates if values are date objects
				if (aValue instanceof Date && bValue instanceof Date) {
					return sortDirection === 'asc' ? aValue.getTime() - bValue.getTime() : bValue.getTime() - aValue.getTime();
				}

				// Compare strings case-insensitively
				if (typeof aValue === 'string' && typeof bValue === 'string') {
					return sortDirection === 'asc' ? aValue.localeCompare(bValue) : bValue.localeCompare(aValue);
				}

				// Default numeric comparison
				return sortDirection === 'asc' ? (aValue > bValue ? 1 : aValue < bValue ? -1 : 0) : aValue < bValue ? 1 : aValue > bValue ? -1 : 0;
			});
		}
		itemsOrder = items.map((item) => item[itemsOrderKey]);
		dispatch('sort', { header, direction: header._sort === 1 ? 'asc' : header._sort === 2 ? 'desc' : 'none' });
	}

	// Selection handling
	const handleCheckboxClickAll = () => {
		// Count how many items are currently checked
		const checkedCount = items.filter((item) => item[checkedKey]).length;

		// If all items are already checked, uncheck all
		// Otherwise, check all items (even if some were already checked)
		const allChecked = checkedCount === items.length;
		const newCheckedState = !allChecked;

		// Apply the new state to all items
		items.forEach((item) => {
			item[checkedKey] = newCheckedState;
		});
		items = [...items];
		itemsOrder = items.map((item) => item[itemsOrderKey]);
		// Update checkedRows
		// checkedRows = items.filter(item => item[checkedKey]);
		// dispatch('selectionChange', { selectedItems: checkedRows });
		dispatch('checkUpdate', { items: items });
	};

	const handleCheckboxClick = (index: number, checked: boolean, event?: MouseEvent | KeyboardEvent) => {
		if (event?.shiftKey && lastClickedCheckbox !== undefined) {
			const start = Math.min(lastClickedCheckbox, index);
			const end = Math.max(lastClickedCheckbox, index);
			const rangeToUpdate = items.slice(start, end + 1);
			for (let item of rangeToUpdate) {
				item[checkedKey] = checked;
			}
			// Force reactivity
			items = [...items];
			// checkedRows = items.filter(item => item[checkedKey]);
			itemsOrder = items.map((item) => item[itemsOrderKey]);
			// dispatch('selectionChange', { selectedItems: checkedRows });
		} else {
			// When not using shift selection, just update this item
			items[index][checkedKey] = checked;
			items = [...items]; // Force reactivity
			itemsOrder = items.map((item) => item[itemsOrderKey]);
		}
		lastClickedCheckbox = index;
		dispatch('checkUpdate', { index, checked });
	};

	// Row click handling
	const handleRowClick = (node: Event, index: number) => {
		if (!items[index] || items[index]['_loading']) return;
		if (rowSelectable) {
			selectedItemID = items[index]?.['id'] ?? undefined;
		}
		let s = isSelectingText ?? false;
		setTimeout(() => {
			if (window && window.getSelection()?.toString()) {
				s = true;
			}
			// ignore if double click or clicking on specific elements like checkboxes
			if (node.type === 'click' && !s && protectGenericClickableElements(node)) {
				dispatch('rowClick', { index, item: items[index] });
			}

			if (rowClick && validateClickableTargets(node)) {
				rowClick(items[index]);
			}
		}, 200);
	};

	// Cell width adjustment
	const handleIncreaseWidth = (header: iDataGridDynamicHeader) => {
		if (!gridContainer) return;
		const headerElement = gridContainer.querySelector(`[data-key="${header.id}"]`);
		if (!headerElement) return;

		const headerWidthMeasure = parseInt(getComputedStyle(headerElement.closest('.grid-cell') as HTMLElement).width) ?? 0;
		const currentWidth = typeof header.width === 'number' ? header.width : parseInt(header.width as string, 10) || header._autoWidth || 100;

		header.width = currentWidth + 50;
		headerItems = [...headerItems];
		dispatch('headerUpdate', { headers: headerItems });
	};

	// Header context menu
	const headerContextItems = (header: iDataGridDynamicHeader) => {
		return [
			// { text: header.visible ? 'Hide Column' : 'Show Column', icon: 'eye', onClick: () => toggleVisible(header) },
			{ text: header.pin ? 'Unpin Column' : 'Pin Column', icon: 'pin', onClick: () => togglePin(header) },
			{ text: 'Sort Ascending', icon: 'sort-amount-asc', onClick: () => toggleSort(header, 'asc'), class: header._sort === 1 ? 't-6 text-primary' : '' },
			{ text: 'Sort Descending', icon: 'sort-amount-desc', onClick: () => toggleSort(header, 'desc'), class: header._sort === 2 ? 't-6 text-primary' : '' },
			{ text: 'Clear Sort', icon: 'trash-o', onClick: () => toggleSort(header, 'clear') },
			{ text: 'Increase Cell Width', icon: 'outline/viewport-wide', onClick: () => handleIncreaseWidth(header) }
		];
	};

	// Column resizing
	let resizing = false;
	let resizeHeader: iDataGridDynamicHeader | null = null;
	let startX = 0;
	let startWidth = 0;
	let resizeIndicatorPosition = 0;
	let showResizeIndicator = false;
	let initialIndicatorPosition = 0;
	let skipAutoWidthRecalc = false;

	function handleResizeStart(e: MouseEvent, header: iDataGridDynamicHeader) {
		if (!enableResizing || !gridContainer) return;
		e.stopPropagation();
		body.classList.add('resizing');
		resizing = true;
		resizeHeader = header;

		const headerElement = gridContainer.querySelector(`[data-key="${header.id}"]`);
		if (!headerElement) return;

		const computedWidth = parseInt(getComputedStyle(headerElement.closest('.grid-cell') as HTMLElement).width) ?? 0;
		const currentWidth = typeof header.width === 'number' ? header.width : parseInt(header.width as string, 10) || header._autoWidth || 100;

		header.width = computedWidth || currentWidth;

		const resizeHandle = e.target as HTMLElement;
		const headerCell = resizeHandle.closest('.grid-cell');
		if (headerCell) {
			const containerRect = gridContainer.getBoundingClientRect();
			const headerRect = headerCell.getBoundingClientRect();

			// Calculate initial positions
			initialIndicatorPosition = headerRect.right - containerRect.left;
			resizeIndicatorPosition = initialIndicatorPosition;
			startX = e.clientX;
			startWidth = typeof header.width === 'number' ? header.width : parseInt(header.width as string, 10) || header._autoWidth || 100;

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
		if (!resizing || !resizeHeader || !gridContainer) return;
		const containerRect = gridContainer.getBoundingClientRect();
		const headerElement = gridContainer.querySelector(`[data-key="${resizeHeader.id}"]`);
		if (!headerElement) return;

		// Get minimum width from CSS or from header
		const minWidthFromCSS = parseFloat(window.getComputedStyle(headerElement).minWidth) || 0;
		const minWidthFromHeader = typeof resizeHeader.minWidth === 'number' ? resizeHeader.minWidth : parseInt(resizeHeader.minWidth as string, 10) || 0;

		const minWidth = Math.min(minWidthFromCSS, minWidthFromHeader, 100);
		const headerRect = headerElement.getBoundingClientRect();
		const headerLeft = headerRect.left - containerRect.left;
		const minPosition = headerLeft + minWidth;

		// Calculate new position
		const diff = e.clientX - startX;
		const newPosition = initialIndicatorPosition + diff;
		resizeIndicatorPosition = Math.max(minPosition, newPosition);
	}

	function handleResizeEnd() {
		if (resizing && resizeHeader) {
			const widthDiff = resizeIndicatorPosition - initialIndicatorPosition;

			// Apply the exact width (round to whole pixels for consistency)
			let newWidth = Math.max(70, Math.round(startWidth + widthDiff));

			// Set explicit width and clear auto width
			resizeHeader.width = newWidth;
			resizeHeader._autoWidth = undefined;

			// Prevent auto-width recalculation from ResizeObserver
			skipAutoWidthRecalc = true;
			setTimeout(() => {
				skipAutoWidthRecalc = false;
			}, 100);

			// Apply width directly to all cells with this header's key within this grid
			const widthPx = `${newWidth}px`;
			const allCells = gridContainer?.querySelectorAll(`[data-key="${resizeHeader.id}"]`) ?? [];
			allCells.forEach((cell) => {
				const el = cell as HTMLElement;
				el.style.width = widthPx;
				el.style.minWidth = widthPx;
				el.style.maxWidth = widthPx;
			});

			// Force reactivity
			headerItems = [...headerItems];

			// Notify parent component
			dispatch('headerUpdate', { headers: headerItems });
		}

		// Clean up
		showResizeIndicator = false;
		resizing = false;
		resizeHeader = null;
		window.removeEventListener('mousemove', handleResizeMove);
		window.removeEventListener('mouseup', handleResizeEnd);
		body?.classList.remove('resizing');
	}

	// Add a function to sync grid layout after DOM updates
	function syncGridLayout() {
		if (!gridContainer || !gridHeader) return;

		headerItems.forEach((header) => {
			const headerCells = gridContainer.querySelectorAll(`[data-key="${header.id}"]`);
			const width = getCellWidth(header);
			const maxW = header.maxWidth ? `${header.maxWidth}px` : width;

			headerCells.forEach((cell) => {
				const el = cell as HTMLElement;
				el.style.width = width;
				el.style.maxWidth = maxW;
			});
		});
	}

	// Column drag-and-drop
	let draggedHeader: iDataGridDynamicHeader | null = null;
	let dragOverHeader: iDataGridDynamicHeader | null = null;
	let isDragging = false;

	function handleDragStart(e: DragEvent, header: iDataGridDynamicHeader) {
		if (!e.dataTransfer || !enableReordering) return;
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

	function handleDragOver(e: DragEvent, header: iDataGridDynamicHeader) {
		if (!draggedHeader || draggedHeader === header || !enableReordering || !gridContainer) return;
		const t = e.target as HTMLElement;
		const cell = t.closest('.grid-cell');
		cell?.classList.add('drag-over');
		const headerCellTexts = gridContainer.querySelectorAll('.headerCellText');
		headerCellTexts.forEach((headerCellText) => headerCellText.classList.remove('dragging'));
		e.preventDefault();
		dragOverHeader = header;
	}

	function handleDragLeave(e: DragEvent, header: iDataGridDynamicHeader) {
		if (!enableReordering) return;
		if (dragOverHeader === header) {
			dragOverHeader = null;
		}
		const t = e.target as HTMLElement;
		const cell = t.closest('.grid-cell');
		cell?.classList.remove('drag-over');
	}

	function handleDragEnd() {
		if (!enableReordering) return;
		const headerCellTexts = gridContainer?.querySelectorAll('.headerCellText') ?? [];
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
		const sourceArray = draggedHeader.pin ? pinnedHeaders : unpinnedHeaders;
		const targetArray = dragOverHeader.pin ? pinnedHeaders : unpinnedHeaders;

		// Get indices
		const fromIndex = sourceArray.indexOf(draggedHeader);
		const toIndex = targetArray.indexOf(dragOverHeader);

		// Remove from source array
		sourceArray.splice(fromIndex, 1);

		// Add to target array
		targetArray.splice(toIndex, 0, draggedHeader);

		// Update frozen status if moving between pinned/unpinned
		if (sourceArray !== targetArray) {
			draggedHeader.pin = dragOverHeader.pin;
		}

		// Update headerItems to reflect the new order
		headerItems = [...pinnedHeaders, ...unpinnedHeaders];

		// Recalculate column widths after reordering
		handleHeaderResize();

		// Notify parent component
		dispatch('headerUpdate', { headers: headerItems });

		// Sync layout after column reordering
		setTimeout(syncGridLayout, 10);

		// Reset drag state
		isDragging = false;
		draggedHeader = null;
		dragOverHeader = null;
	}

	export const exportedMethods = {
		refreshLayout,
		isItemSelected: (itemId: any) => items.find((item) => item[idField] === itemId)?.[checkedKey] || false,
		selectItem: (itemId: any, selected: boolean) => {
			const item = items.find((item) => item[idField] === itemId);
			if (item) {
				item[checkedKey] = selected;
				items = [...items];
				// checkedRows = items.filter(item => item[checkedKey]);
				itemsOrder = items.map((item) => item[itemsOrderKey]);
				// dispatch('selectionChange', { selectedItems: checkedRows });
			}
		},
		// getSelectedItems: () => checkedRows,
		clearSelection: () => {
			items.forEach((item) => (item[checkedKey] = false));
			items = [...items];
			// checkedRows = [];
			itemsOrder = items.map((item) => item[itemsOrderKey]);
			// dispatch('selectionChange', { selectedItems: [] });
		},
		selectAll: () => {
			items.forEach((item) => (item[checkedKey] = true));
			items = [...items];
			// checkedRows = [...items];
			itemsOrder = items.map((item) => item[itemsOrderKey]);
			// dispatch('selectionChange', { selectedItems: checkedRows });
		}
	};

	// Trigger a resize when items change to ensure correct layout
	$: if (isMounted && items && items.length > 0) {
		// When items change, we might need to adjust layout
		setTimeout(() => {
			handleHeaderResizeCaller();
			if (initialLayoutComplete) {
				// Additional call to ensure widths are correctly applied
				setTimeout(ensureInitialWidths, 50);
			}
		}, 1);
	}

	// Helper function to calculate consistent cell width
	function getCellWidth(header: iDataGridDynamicHeader): string {
		let width: number;

		if (header.width) {
			width = typeof header.width === 'number' ? header.width : parseInt(header.width as string, 10);
		} else if (header._autoWidth) {
			width = Math.max(100, Math.floor(header._autoWidth)); // Floor to ensure pixel precision
		} else {
			width = header.minWidth ? (typeof header.minWidth === 'number' ? header.minWidth : parseInt(header.minWidth as string, 10)) : 100;
		}

		let r = width ? width : 70;

		return `${r}px`;
	}

	function getCellMinWidth(header: iDataGridDynamicHeader): string {
		return `${header.minWidth || 70}px`;
	}

	function getCellMaxWidth(header: iDataGridDynamicHeader): string {
		if (header.maxWidth) {
			return `${header.maxWidth}px`;
		}
		return getCellWidth(header);
	}

	// Add function to ensure initial widths are applied correctly
	function ensureInitialWidths() {
		if (!gridContainer || !gridHeader) return;

		const allHeaders = [...pinnedHeaders, ...unpinnedHeaders].filter((h) => h.visible !== false);

		allHeaders.forEach((header) => {
			const width = getCellWidth(header);
			const maxW = header.maxWidth ? `${header.maxWidth}px` : width;
			const headerCells = gridContainer.querySelectorAll(`[data-key="${header.id}"]`);

			headerCells.forEach((cell) => {
				const el = cell as HTMLElement;
				el.style.width = width;
				el.style.maxWidth = maxW;
			});
		});

		allHeaders.forEach((header) => {
			const headerCells = gridContainer.querySelectorAll(`[data-key="${header.id}"]`);
			const width = getCellWidth(header);
			const maxW = header.maxWidth ? `${header.maxWidth}px` : width;

			headerCells.forEach((cell) => {
				void (cell as HTMLElement).offsetWidth;
				const el = cell as HTMLElement;
				el.style.width = width;
				el.style.maxWidth = maxW;
			});
		});

		void gridContainer.offsetWidth;
	}

	// Add function to track original indexes
	function applyOriginalIndexes() {
		if (items.length > 0) {
			items.forEach((item, index) => {
				// Use Symbol to avoid property name collisions
				item['_originalIndex'] = index;
			});
		}
	}

	let recSearchTmr: NodeJS.Timeout | undefined;
	let refSearch: HTMLElement;
	let searchIsolate: number = 0;
	let searchString: string = '';
	let isSearching: boolean = false;
	let searchResultItems: Array<T> = [];
	let searchItems: Array<T> = [];

	const searchTable = () => {
		clearTimeout(recSearchTmr);
		isSearching = true;
		recSearchTmr = setTimeout(function () {
			let unsearchedItems = structuredClone($$props.items) ?? [];
			if ($$props.items !== undefined) {
				if (searchString) {
					searchResultItems = unsearchedItems.filter((item) => deepSearch(item, searchString.toLowerCase().trimLeft().trimRight()));
				} else {
					searchResultItems = unsearchedItems ?? [];
				}
			} else {
				const filter = searchString.toUpperCase();
				const table = document.getElementById(id);
				const tr = table?.querySelectorAll('.g-r');
				if (tr) {
					// Loop through all table rows, and hide those who don't match the search query
					for (let i = 0; i < tr.length; i++) {
						if (filter === '') {
							tr[i]['style'].display = '';
							continue;
						}
						let td;
						if (searchIsolate && searchIsolate !== -100) {
							td = [tr[i].querySelectorAll('.g-c')[searchIsolate]];
						} else {
							td = tr[i].querySelectorAll('.g-c');
						}
						let found = false;
						tdsearch: for (let a = 0; a < td.length; a++) {
							if (td[a]) {
								const txtValue = td[a].textContent || td[a].innerText;
								if (txtValue.toUpperCase().indexOf(filter) > -1) {
									found = true;
									break tdsearch;
								}
							}
						}
						tr[i]['style'].display = found ? '' : 'none';
					}
				}
			}
			items = structuredClone(searchResultItems) ?? [];
			items.sort((a, b) => itemsOrder.indexOf(a[itemsOrderKey]) - itemsOrder.indexOf(b[itemsOrderKey]));
			setTimeout(function () {
				isSearching = false;
			}, 200);
		}, 250);
	};

	const clearSearch = () => {
		searchString = '';
		searchTable();
	};
</script>

{#if search || $$slots['toolbar-left'] || $$slots['toolbar-right']}
	<div class="grid-header-toolbar mb-2 flex w-full! items-end gap-1.5 {toolbarClassName}">
		<slot name="toolbar-left" />
		<div class="ms-auto">
			<slot name="toolbar-right" />
		</div>

		<div class="dw25 ms-auto flex w-full! flex-shrink-1 flex-row gap-1 {toolBarSearchWrapperClassName}" style={$device.desktop ? 'min-width: 240px;' : ''}>
			{#if search}
				<slot name="toolbar-search-above" />
				<div class="dgSearch flex w-full! flex-shrink-1 flex-row gap-1" bind:this={refSearch}>
					<div class="z2 relative flex flex-1">
						<span class="z3 translate-middle-y absolute top-1/2 ms-2" style="height:14px">
							{#if isSearching}
								<SvgIcon icon="/nopack/animated-fixed-loader" fill="grey" size={15} />
							{:else}
								<SvgIcon icon="search-find" fill="grey" size={14} />
							{/if}
						</span>
						<input type="text" id="recSearchA" class="recSearch form-control {searchSize} pl30 fs90 pe-9" bind:value={searchString} on:input={searchTable} placeholder="Search..." autocomplete="off" />

						{#if searchString != ''}
							<span
								class="z3 translate-middle-y absolute top-1/2"
								style="right: 10px; cursor: pointer;"
								on:click={clearSearch}
								role="button"
								tabindex="0"
								on:keyup={(e) => e.key === 'Enter' && clearSearch()}
							>
								<span class="bg-default p5 br-100 flex items-center justify-center" style="width:24px; height:24px;">
									<SvgIcon icon="close" className="svg-10 p0 m0" />
								</span>
							</span>
						{/if}
					</div>
				</div>
			{/if}
			<slot name="toolbar-search-right" />
		</div>
	</div>
{/if}

<!-- Mobile Card Mode -->
{#if !$device.desktop && $$slots['mobileCard']}
	<div bind:this={gridContainer} {id} class="gridVirtual grid-container mobile-card-mode {tableClassName}" role="list">
		{#if isMounted}
			<VirtualList2Unframed {items} {itemHeight} {overscanRows} {noDataMessage}>
				<div slot="header" class="hidden"></div>
				<div
					data-index={rowIndex}
					slot="item"
					let:index={rowIndex}
					let:item={rowData}
					let:style
					{style}
					class="mobile-card-row {itemRowClassName}"
					class:c-p={rowClick !== undefined}
					on:click={(e) => handleRowClick(e, rowIndex)}
					on:keyup={(e) => e.key === 'Enter' && handleRowClick(e, rowIndex)}
					role="button"
					tabindex={0}
				>
					<div class="mobile-card-wrapper pb-1">
						{#if $$slots['actions'] && showActionsColumn}
							<div class="mobile-card-actions">
								<slot name="actions" item={items[rowIndex]} index={rowIndex} />
							</div>
						{/if}
						<div class="bg-frame b-r b-1 b-light flex h-full w-full p-3">
							<slot name="mobileCard" item={items[rowIndex]} index={rowIndex} />
						</div>
					</div>
				</div>
			</VirtualList2Unframed>
		{:else}
			<div class="flex flex-col items-center justify-center gap-2 p-3">
				<span class="text-muted">Loading...</span>
			</div>
		{/if}
	</div>
{:else}
	<!-- Desktop Grid Mode -->
	<div
		bind:this={gridContainer}
		{id}
		class="gridVirtual grid-container {tableClassName}"
		class:reorderable={enableReordering}
		class:wgl={showGridLines}
		tabindex="0"
		role="grid"
		class:haspinnedcolumns={pinnedHeaders.length > 0 || showCheckboxes}
		style="--actions-width: {actionsColumnWidth}px;"
	>
		{#if showResizeIndicator && enableResizing}
			<div class="resize-indicator" style="left: {resizeIndicatorPosition}px; height: {gridContainer?.scrollHeight}px;" />
		{/if}
		{#if isMounted}
			<VirtualList2Unframed {items} {itemHeight} {overscanRows} {noDataMessage}>
				<div slot="header" bind:this={gridHeader} class="grid-header bg-blur {headerClassName}">
					<div class="pinned-columns" class:hidden={pinnedHeaders.length === 0 && !showCheckboxes}>
						{#if showCheckboxes}
							<div class="grid-tick ns flex items-center justify-center">
								<Checkbox size="sm" checked={items.length > 0 && items.every((item) => item[checkedKey])} on:change={() => handleCheckboxClickAll()} />
							</div>
						{/if}
						{#each pinnedHeaders as header, headerIndex (header.id || `pinned-${headerIndex}`)}
							{#if header.visible !== false}
								<div
									data-key={header.id}
									class="grid-cell bg-blur"
									class:data-icon-only={header.format === '~icon~'}
									style="width: {getCellWidth(header)}; min-width: {getCellMinWidth(header)}; max-width: {getCellMaxWidth(header)};"
								>
									<div
										class="headerCellText lh-1 flex-1 truncate"
										class:sortable={header.sortable}
										draggable={enableReordering ? 'true' : 'false'}
										on:dragstart={(e) => handleDragStart(e, header)}
										on:dragover={(e) => handleDragOver(e, header)}
										on:dragleave={(e) => handleDragLeave(e, header)}
										on:dragend={handleDragEnd}
										on:click={() => handleSort(header)}
										on:keyup={(e) => e.key === 'Enter' && handleSort(header)}
										role="cell"
										tabindex="0"
										data-tip={header.tooltip ?? undefined}
									>
										{header.text}
										{#if header.tooltip}
											<span class="grid-hdr-cell-sorticon relative ps-1" style="margin-top:-1px;">
												<SvgIcon icon="info" className="text-muted-light" size={10} />
											</span>
										{/if}
										<span class="grid-hdr-cell-sorticon ps-1" class:invisible={header._sort === undefined || header._sort === 0}>
											<SvgIcon
												icon={header._sort === 1 ? 'sort-amount-asc' : 'sort-amount-desc'}
												className={header._sort !== undefined && header._sort !== 0 ? 'text-primary' : 'text-muted-light'}
												size={10}
											/>
										</span>
									</div>
									<div class="header-actions">
										<span class="t-4 cursor-pointer">
											<Context
												items={headerContextItems(header)}
												portalToBody
												sizeY={22}
												sizeX={22}
												icon="arrow-down"
												round
												iconSize={10}
												itemsIconSize={14}
												className={header._sort !== undefined && header._sort !== 0 ? 'primary light' : 'bg-transparent'}
												kind={header._sort !== undefined && header._sort !== 0 ? 'primary light' : 'transparent'}
											/>
										</span>
									</div>
									{#if enableResizing}
										<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
									{/if}
								</div>
							{/if}
						{/each}
					</div>
					<div class="unpinned-columns">
						{#each unpinnedHeaders as header, headerIndex (header.id || `unpinned-${headerIndex}`)}
							{#if header.visible !== false}
								<div
									data-key={header.id}
									class="grid-cell"
									class:data-icon-only={header.format === '~icon~'}
									style="width: {getCellWidth(header)}; min-width: {getCellMinWidth(header)}; max-width: {getCellMaxWidth(header)};"
								>
									<div
										class="headerCellText lh-1 flex-1 truncate"
										class:sortable={header.sortable}
										draggable={enableReordering ? 'true' : 'false'}
										on:dragstart={(e) => handleDragStart(e, header)}
										on:dragover={(e) => handleDragOver(e, header)}
										on:dragleave={(e) => handleDragLeave(e, header)}
										on:dragend={handleDragEnd}
										on:click={() => handleSort(header)}
										on:keyup={(e) => e.key === 'Enter' && handleSort(header)}
										role="cell"
										tabindex="0"
										data-tip={header.tooltip ?? undefined}
									>
										{header.text}
										{#if header.tooltip}
											<span class="grid-hdr-cell-sorticon relative ps-1" style="margin-top:-1px;">
												<SvgIcon icon="info" className="text-muted-light" size={10} />
											</span>
										{/if}
										<span class="grid-hdr-cell-sorticon ps-1" class:invisible={header._sort === undefined || header._sort === 0}>
											<SvgIcon
												icon={header._sort === 1 ? 'sort-amount-asc' : 'sort-amount-desc'}
												className={header._sort !== undefined && header._sort !== 0 ? 'text-primary' : 'text-muted-light'}
												size={10}
											/>
										</span>
									</div>
									<div class="header-actions">
										<span class="t-4 cursor-pointer">
											<Context
												items={headerContextItems(header)}
												portalToBody
												sizeY={22}
												sizeX={22}
												round
												icon="arrow-down"
												iconSize={10}
												itemsIconSize={14}
												allowItemsIcon
												className={header._sort !== undefined && header._sort !== 0 ? 'primary light' : 'bg-transparent'}
												kind={header._sort !== undefined && header._sort !== 0 ? 'primary light' : 'transparent'}
											/>
										</span>
									</div>
									{#if enableResizing}
										<div class="resize-handle" on:mousedown={(e) => handleResizeStart(e, header)}></div>
									{/if}
								</div>
							{/if}
						{/each}
					</div>
					{#if showActionsColumn}
						<div class="right-pinned-columns">
							<div
								class="grid-cell actions-cell"
								style="width: {actionsColumnWidth}px; min-width: {actionsColumnWidth}px; max-width: {actionsColumnWidth}px; overflow: visible; border-right: none;"
								data-key="actions-column"
							>
								<div class="headerCellText flex-1" style="pointer-events: none;">
									<!-- Empty header for actions column -->
								</div>
							</div>
						</div>
					{/if}
				</div>

				<div
					data-index={rowIndex}
					slot="item"
					let:index={rowIndex}
					let:item={rowData}
					let:style
					{style}
					class="grid-row {itemRowClassName}"
					class:c-p={rowSelectable || rowClick !== undefined}
					use:hoverElement={{ enabled: true, delay: 0 }}
					class:rowActive={rowSelectable && selectedItemID && rowData?.id === selectedItemID}
					on:mouseenter={() => (hoverIndex = rowIndex)}
					on:mouseleave={() => (hoverIndex = -1)}
					on:click={(e) => handleRowClick(e, rowIndex)}
					on:keyup={(e) => e.key === 'Enter' && handleRowClick(e, rowIndex)}
					role="row"
					tabindex={0}
				>
					{#if items[rowIndex] && items[rowIndex]['_loading']}
						<div class="unpinned-columns">
							<div class="grid-tick ns relative" style="z-index: 2; background:none !important;">
								<span class="text-muted-light fs90">{rowIndex + 1}</span>
							</div>
							<div class="grid-cell relative ps-2" style="width: 200px; z-index: 2; background:none !important;">
								<span class="text-muted-light fs90">Loading...</span>
							</div>
							<div class="translate-middle-y z1 absolute start-0 w-full!" style="top: 50%;">
								<!-- Loading indicator -->
								<div class="content-loader"></div>
							</div>
						</div>
						{#if showActionsColumn}
							<div class="right-pinned-columns">
								<div
									class="grid-cell actions-cell"
									style="width: {actionsColumnWidth}px; min-width: {actionsColumnWidth}px; max-width: {actionsColumnWidth}px; overflow: visible; border-right: none;"
									data-key="actions-column"
								>
									<!-- Empty during loading -->
								</div>
							</div>
						{/if}
					{:else}
						<div class="pinned-columns" class:hidden={pinnedHeaders.length === 0 && !showCheckboxes}>
							{#if showCheckboxes}
								<div
									class="grid-tick ns"
									on:click|stopPropagation={(e) => {
										items[rowIndex][checkedKey] = !items[rowIndex][checkedKey];
										handleCheckboxClick(rowIndex, items[rowIndex][checkedKey] ?? false, e);
									}}
									on:keyup|stopPropagation={(e) => {
										if (e.key === 'Enter') {
											items[rowIndex][checkedKey] = !items[rowIndex][checkedKey];
											handleCheckboxClick(rowIndex, items[rowIndex][checkedKey] ?? false, e);
										}
									}}
									role="checkbox"
									tabindex="0"
									aria-checked={items[rowIndex][checkedKey]}
								>
									{#if hoverIndex === rowIndex || items[rowIndex][checkedKey]}
										<Checkbox size="sm" checked={items[rowIndex][checkedKey]} />
									{:else}
										<span class="text-muted-light fs90">{rowIndex + 1}</span>
									{/if}
								</div>
							{/if}
							{#each pinnedHeaders as header, headerIndex (header.id || `pinned-${headerIndex}`)}
								{#if header.visible !== false}
									<div
										data-key={header.id}
										class="grid-cell {header.cellClass ?? ''}"
										class:data-icon-only={header.format === '~icon~'}
										style="width: {getCellWidth(header)}; min-width: {getCellMinWidth(header)}; max-width: {getCellMaxWidth(header)};"
										role="cell"
										tabindex="0"
									>
										{#if header && header.customCellID}
											<slot name="customCell" item={items[rowIndex]} {header} {hoverIndex} index={rowIndex} />
										{:else}
											<slot name="cell" {header} item={items[rowIndex]}>
												{#if customCellComponent}
													<svelte:component this={customCellComponent} {header} valueKey={customCellValueKey} data={customCellData} item={items[rowIndex]} />
												{:else if header.component}
													<!-- Only render component if it's a valid component -->
													{@const component = header.component}
													{#if typeof component === 'function' || typeof component === 'object'}
														<svelte:component this={component} {header} item={items[rowIndex]} />
													{:else}
														<span class="cell-text">Invalid component</span>
													{/if}
												{:else}
													<GridVirtualCell rowHover={hoverIndex === rowIndex} item={items[rowIndex]} {header} />
												{/if}
											</slot>
										{/if}
									</div>
								{/if}
							{/each}
						</div>
						<div class="unpinned-columns">
							{#each unpinnedHeaders as header, headerIndex (header.id || `unpinned-${headerIndex}`)}
								{#if header.visible !== false}
									<div
										data-key={header.id}
										class="grid-cell {focusedCell.row === rowIndex && focusedCell.cellKey === header.id ? 'focused' : ''} {header.cellClass ?? ''}"
										class:data-icon-only={header.format === '~icon~'}
										style="width: {getCellWidth(header)}; min-width: {getCellMinWidth(header)}; max-width: {getCellMaxWidth(header)};"
										role="cell"
										tabindex="0"
									>
										{#if header && header.customCellID}
											<slot name="customCell" item={items[rowIndex]} {header} {hoverIndex} index={rowIndex} />
										{:else if header.dataType}
											<CellContentProcessor rowHover={hoverIndex === rowIndex} {header} item={items[rowIndex]} />
										{:else}
											<slot name="cell" {header} item={items[rowIndex]}>
												{#if customCellComponent}
													<svelte:component this={customCellComponent} valueKey={customCellValueKey} data={customCellData} {header} item={items[rowIndex]} />
												{:else if header.component}
													<!-- Only render component if it's a valid component -->
													{@const component = header.component}
													{#if typeof component === 'function' || typeof component === 'object'}
														<svelte:component this={component} {header} item={items[rowIndex]} />
													{:else}
														<span class="cell-text">Invalid component</span>
													{/if}
												{:else}
													<GridVirtualCell rowHover={hoverIndex === rowIndex} item={items[rowIndex]} {header} />
													<!-- <CellContentProcessor {header} item={items[rowIndex]} /> -->
												{/if}
											</slot>
										{/if}
									</div>
								{/if}
							{/each}
						</div>
						{#if showActionsColumn}
							<div class="right-pinned-columns">
								<div
									class="grid-cell actions-cell"
									style="width: {actionsColumnWidth}px; min-width: {actionsColumnWidth}px; max-width: {actionsColumnWidth}px; overflow: visible; border-right: none;"
									data-key="actions-column"
									role="cell"
									tabindex="0"
								>
									{#if $$slots['actions']}
										<slot name="actions" item={items[rowIndex]} {rowIndex}>
											<!-- Default empty actions column -->
										</slot>
									{/if}
								</div>
							</div>
						{/if}
					{/if}
				</div>
			</VirtualList2Unframed>
		{:else}
			<div class="flex flex-col items-center justify-center gap-2 p-3">
				<span class="text-muted">Loading...</span>
			</div>
		{/if}
	</div>
{/if}

<svelte:window on:resize={handleHeaderResizeCaller} />

<style>
	/* Add this at the beginning of the style block to ensure all elements use the same box-sizing model */
	.grid-container *,
	.grid-container *::before,
	.grid-container *::after {
		box-sizing: border-box;
	}

	.grid-container {
		position: relative;
		overflow: visible;
		min-width: 0;
		max-width: 100%;
		width: 100%;
		height: auto;
		border-left: 1px solid var(--border-color);
		border-right: 1px solid var(--border-color);
		border-bottom: 1px solid var(--border-color);
		border-top: 1px solid var(--border-color);
		border-radius: var(--border-radius);
		margin-bottom: 0;
		display: flex;
		flex-direction: column;
		/* Prevent Firefox scroll anchoring issues */
		overflow-anchor: none;
		/* border-width: 0px; */
	}

	.grid-container.mobile-card-mode {
		border: none;
		background: transparent;
	}

	.mobile-card-row {
		width: 100%;
	}

	.mobile-card-wrapper {
		position: relative;
		width: 100%;
		max-height: 100%;
		height: 100%;
		overflow: hidden;
	}

	.mobile-card-actions {
		position: absolute;
		top: 8px;
		right: 8px;
		z-index: 2;
	}
	:global(div[slot='mobileCard']) {
		width: 100%;
		max-height: 100%;
		height: 100%;
		overflow: hidden;
	}

	.grid-header {
		display: flex;
		position: sticky;
		/* Align just below the main app header */
		/* top: var(--app-header-height, 0px); */

		z-index: 2;
		min-width: 100%;
		border-bottom: 1px solid var(--border-color);
		/* border-top: 1px solid var(--border-color); */
		/* border-top-left-radius: var(--border-radius);
		border-top-right-radius: var(--border-radius); */
		/* border-right: 1px solid var(--border-color); */
		width: fit-content;
		font-size: 0.7rem;
		font-weight: 600;
		color: #656f7d;
		height: 34px;
		white-space: nowrap;
	}

	.grid-header .right-pinned-columns {
		position: sticky;
		right: 0;
		z-index: 3;
		background: var(--bg-frame);
		border-left: 1px solid var(--border-color);
		/* box-shadow: -3px 0 5px -3px rgba(0, 0, 0, 0.15); */
		height: 100%;
	}

	.grid-header .grid-cell {
		background: none;
		min-width: 100px;
		border-right: none;
		height: 100%;
		border-right: 1px solid transparent;
		padding: 0px;
	}
	.grid-header .grid-cell:last-of-type {
		border-top-right-radius: var(--border-radius);
		border-right: 1px solid transparent !important;
		/* border-right: none; */
		/* border-right: 1px solid var(--border-color); */
	}
	.grid-header .grid-cell:first-of-type {
		border-top-left-radius: var(--border-radius);
		/* border-left: 1px solid var(--border-color); */
	}

	.grid-header .grid-cell.data-icon-only {
		min-width: 65px;
	}

	.grid-header .grid-cell > div {
		padding: 2px 4px;
		font-size: 0.72rem;
	}

	.grid-header .grid-tick {
		background: var(--bg-frame);
		width: 30px !important;
		min-width: 30px !important;
		max-width: 30px !important;
		border-right: none;
		flex: none;
	}
	.wgl .grid-header .grid-tick {
		border-right: 1px solid var(--border-color-light, rgba(0, 0, 0, 0.05));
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
		width: fit-content;
		flex: none;
	}

	.unpinned-columns {
		width: 100%;
	}
	/* .grid-header .pinned-columns .grid-cell {
		backdrop-filter: blur(10px);
	} */

	.pinned-columns .grid-cell:last-of-type {
		border-right: 2px solid var(--border-color);
		border-top-right-radius: 0px;
	}

	.unpinned-columns {
		overflow-x: visible;
		flex: 1;
	}

	.unpinned-columns .grid-cell:last-child {
		/* border-right: 1px solid var(--border-color); */
	}
	.haspinnedcolumns .unpinned-columns .grid-cell:first-child {
		border-left: none;
		border-top-left-radius: 0px;
	}

	.right-pinned-columns {
		position: sticky;
		right: 0;
		z-index: 3;
		background: var(--bg-frame);
		border-left: 1px solid var(--border-color);
	}

	.right-pinned-columns:focus-within {
		z-index: 4;
	}

	.grid-row {
		display: flex;
		min-width: 100%;
		width: fit-content;
		border-bottom: 1px solid var(--border-color);
		/* border-right: 1px solid var(--border-color); */
		transform: none !important;
		overflow: visible;
		/* Prevent Firefox scroll anchoring on individual rows */
		overflow-anchor: none;
	}
	.grid-row:last-of-type {
		border-bottom: none;
	}

	.grid-row:last-of-type {
		border-bottom-right-radius: var(--border-radius);
		border-bottom-left-radius: var(--border-radius);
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
		align-items: safe center !important;
		background: var(--table-td-bg);
		min-width: 100px;
		position: relative;
		padding: 0 8px;
		flex: none;
	}

	.grid-row:last-child .grid-cell:first-child {
		border-bottom-left-radius: var(--border-radius);
	}

	.grid-cell.data-icon-only {
		min-width: 65px;
	}

	:not(.grid-header) .grid-tick {
		display: flex;
		align-items: center;
		justify-content: center;
		width: 30px !important;
		min-width: 30px !important;
		max-width: 30px !important;
		font-size: 11px;
		line-height: 12px;
		background: var(--table-td-bg);
		border-top-left-radius: var(--border-radius);
		border-right: none;
		flex: none;
	}
	.wgl .grid-tick {
		border-right: 1px solid var(--border-color-light, rgba(0, 0, 0, 0.05));
	}

	.cell-text {
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
		font-size: 0.85rem;
	}

	/* Grid hover and active states */
	:global(
		.gridVirtual .grid-row.hover,
		.gridVirtual .grid-row.hover .grid-cell,
		.gridVirtual .grid-row.hover .grid-tick,
		.gridVirtual .grid-row.rowActive .grid-cell,
		.gridVirtual .grid-row.rowActive .grid-tick
	) {
		background-color: var(--primary-light);
	}
	:global(.gridVirtual .grid-row.rowActive .grid-cell, .gridVirtual .grid-row.rowActive .grid-tick) {
		border-top: 1px solid var(--primary-light-border);
		border-bottom: 1px solid var(--primary-light-border);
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
		justify-content: start;
		gap: 4px;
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

	/* Resize cursor styles */
	:global(body.resizing) {
		cursor: col-resize;
		user-select: none !important;
	}

	.reorderable .headerCellText {
		cursor: grab;
	}

	.grid-cell.dragging {
		opacity: 0.5;
		cursor: grabbing;
	}

	.grid-cell.drag-over {
		border-left: 2px solid #2196f3;
	}

	.headerCellText {
		height: 100%;
		display: flex;
		align-items: center;
		justify-content: start;
		padding-left: 8px !important;
	}
	.headerCellText.dragging {
		opacity: 0.5;
		cursor: grabbing !important;
	}
	.headerCellText.sortable {
		cursor: pointer;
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

	.content-loader {
		height: 10px;
		background: linear-gradient(90deg, #f0f0f0 25%, #e0e0e0 50%, #f0f0f0 75%);
		background-size: 200% 100%;
		animation: loading 1.5s infinite;
	}

	@keyframes loading {
		0% {
			background-position: 200% 0;
		}
		100% {
			background-position: -200% 0;
		}
	}

	.grid-header .grid-cell.actions-cell {
		justify-content: center;
		background: var(--bg-frame);
		/* border-left: 2px solid var(--border-color); */
		position: relative;
		z-index: 4;
		/* box-shadow: -2px 0 4px -2px rgba(0, 0, 0, 0.1); */
		border-right: none !important;
		overflow: visible !important;
		max-width: var(--actions-width, 80px) !important;
	}

	.grid-cell.actions-cell {
		justify-content: end;
		background: var(--bg-frame);
		overflow: visible !important;
		max-width: var(--actions-width, 80px) !important;
		height: 100%;
		position: relative;
		z-index: 3;
	}

	:global(.gridVirtual .grid-row.hover .right-pinned-columns .grid-cell, .gridVirtual .grid-row.rowActive .right-pinned-columns .grid-cell) {
		background-color: var(--primary-light);
	}

	/* desktop only */
	@media (min-width: 992px) {
		.grid-header:hover .grid-cell {
			border-right: 1px solid var(--border-color);
			/* outline: 1px solid var(--border-color); */
		}
		.headerCellText.sortable:hover {
			background: #0707070a;
		}
		:global(html[data-theme='dark'] .headerCellText.sortable:hover) {
			background: #41414128 !important;
		}
		.headerCellText.sortable:hover .grid-hdr-cell-sorticon {
			visibility: visible !important;
		}
	}
</style>
