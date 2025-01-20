<script lang="ts">
	import { onMount, onDestroy, tick } from 'svelte';
	import Storage from '$lib/services/utilities/storage';
	import { get } from 'svelte/store';
	import { CustomizeGridInterface, CustomizeGrid, AssetDetails, AssetsManagementInterface, type AssetsManagementInterfaceMethods } from '../services';
	import { Tabs, Button, Label, Charts, Input, Context, SvgIcon, Accordion, Status, ToggleSwitch } from '$lib/services/elements';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { createEventDispatcher } from 'svelte';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Dropdown from '$lib/components/elements/Dropdown.svelte';
	import WorkersGridCellItem from './WorkersGridCellItem.svelte';
	import ActiveStatus from './ActiveStatus.svelte';
	import { fly, crossfade } from 'svelte/transition';
	import { flip } from 'svelte/animate';

	const [send, receive] = crossfade({
		duration: 300,
		fallback(node) {
			return {
				duration: 300,
				css: (t) => `
					transform: translateY(${(1 - t) * 20}px);
					opacity: ${t}
				`
			};
		}
	});

	let width = 350;
	let draggedIndex = -1;
	let dragOverIndex = -1;
	let isDragging = false;
	let scrollInterval: NodeJS.Timeout | null = null;
	let scrollablePane: HTMLElement;

	const SCROLL_SPEED = 5; // pixels per tick
	const SCROLL_THRESHOLD = 50; // pixels from edge to trigger scroll

	const core = new CustomizeGrid();
	const coreDetails = new AssetDetails();
	let isMounted = false;
	const dispatch = createEventDispatcher();
	const storage = new Storage();

	let topHeight = 0;

	function handleDragStart(e: DragEvent, index: number) {
		isDragging = true;
		draggedIndex = index;
		if (e.dataTransfer) {
			e.dataTransfer.effectAllowed = 'move';
			e.dataTransfer.setDragImage(e.target as Element, 0, 0);
		}
		const target = e.target as HTMLElement;
		target.classList.add('dragging');
	}

	function handleDragOver(e: DragEvent, index: number) {
		e.preventDefault();
		if (!isDragging || draggedIndex === index) return;

		checkForScroll(e);

		const state = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const items = state.headerItems;
		const draggedItem = items[draggedIndex];
		const targetItem = items[index];

		// Don't allow pinned items to move below unpinned ones and vice versa
		if ((draggedItem.frozen && !targetItem.frozen && index > draggedIndex) || (!draggedItem.frozen && targetItem.frozen && index < draggedIndex)) {
			return;
		}

		const target = e.target as HTMLElement;
		const headerItem = target.closest('#headerItem');
		if (headerItem) {
			dragOverIndex = index;

			// Remove outline from all items first
			document.querySelectorAll('#headerItem').forEach((item) => {
				item.classList.remove('drag-over');
			});

			// Always add the outline to the current target
			headerItem.classList.add('drag-over');
		}
	}

	function handleDragLeave(e: DragEvent) {
		e.preventDefault();
		// Only remove the outline if we're actually leaving the item
		// and not just moving between child elements
		const target = e.target as HTMLElement;
		const headerItem = target.closest('#headerItem');
		const relatedTarget = e.relatedTarget as HTMLElement;

		if (headerItem && !headerItem.contains(relatedTarget)) {
			headerItem.classList.remove('drag-over');
		}
	}

	let dropTmr: NodeJS.Timeout;
	function handleDrop(e: DragEvent, index: number) {
		e.preventDefault();
		if (draggedIndex === index || !isDragging) return;

		const state = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
		const items = [...state.headerItems];
		const draggedItem = items[draggedIndex];
		const targetItem = items[index];

		// Don't allow pinned items to move below unpinned ones and vice versa
		if ((draggedItem.frozen && !targetItem.frozen && index > draggedIndex) || (!draggedItem.frozen && targetItem.frozen && index < draggedIndex)) {
			cleanupDragState();
			return;
		}

		// Remove the dragged item
		items.splice(draggedIndex, 1);
		// Insert it at the new position
		items.splice(index, 0, draggedItem);

		clearTimeout(dropTmr);
		dropTmr = setTimeout(() => {
			AssetsManagementInterface.update((state) => ({
				...state,
				headerItems: items
			}));
		}, 100);

		// Reset drag state
		cleanupDragState();
	}

	function handleDragEnd(e: DragEvent) {
		e.preventDefault();
		cleanupDragState();
	}

	function checkForScroll(e: DragEvent) {
		if (!scrollablePane || !isDragging) return;

		const container = scrollablePane.getBoundingClientRect();
		const mouseY = e.clientY;
		const headerHeight = 62; // Match the header height from the template

		// Clear any existing scroll interval
		if (scrollInterval) {
			clearInterval(scrollInterval);
			scrollInterval = null;
		}

		// Check if we're near the top or bottom edges
		// For top scroll, we check against container.top + headerHeight
		if (mouseY < container.top + headerHeight + SCROLL_THRESHOLD && scrollablePane.scrollTop > 0) {
			// Scroll up
			scrollInterval = setInterval(() => {
				scrollablePane.scrollTop -= SCROLL_SPEED;
			}, 16);
		} else if (mouseY > container.bottom - SCROLL_THRESHOLD && scrollablePane.scrollTop < scrollablePane.scrollHeight - scrollablePane.clientHeight) {
			// Scroll down
			scrollInterval = setInterval(() => {
				scrollablePane.scrollTop += SCROLL_SPEED;
			}, 16);
		}
	}

	function cleanupDragState() {
		isDragging = false;
		draggedIndex = -1;
		dragOverIndex = -1;
		if (scrollInterval) {
			clearInterval(scrollInterval);
			scrollInterval = null;
		}
		// Clean up any lingering drag classes
		document.querySelectorAll('#headerItem').forEach((item) => {
			item.classList.remove('dragging', 'drag-over');
		});
	}

	onMount(async () => {
		await coreDetails.clear();
		await tick();
		isMounted = true;
		// Cleanup on page unload
		window.addEventListener('unload', cleanupDragState);
	});

	onDestroy(async () => {
		await tick();
		width = 0;
		isMounted = false;
		await core.clear();
		dispatch('close');
		window.removeEventListener('unload', cleanupDragState);
		if (scrollInterval) {
			clearInterval(scrollInterval);
		}
	});
</script>

{#if isMounted && $CustomizeGridInterface.open}
	<div in:fly={{ duration: 200, x: 300, opacity: 1 }} class="assetDetailsPanel d-flex flex-column" bind:offsetWidth={width} style="width: {width}px;" role="cell" tabindex="0">
		<div class="d-flex flex-grow-0 p-3 ai-c jc-between position-absolute bg-blur z2 w100" style="height:62px;">
			<span class="t-6">Customize Grid</span>
			<div class="position-absolute l-t50 end-0 pe-3">
				<Button icon="close" data-tip="Close Details" kind="transparent" iconSize={14} size="sm" onClick={() => core.clear()} />
			</div>
		</div>
		<div id="scrollablePane" bind:this={scrollablePane} class="d-flex p-3 pt-0 flex-column position-relative" style="height:calc(100% - 5px); padding-top:62px !important;">
			<div class="d-flex flex-column gap-1">
				{#each $AssetsManagementInterface.headerItems as header, index (header.bindName)}
					<div
						id="headerItem"
						class="d-flex flex-row gap-1 jc-between ai-c b-r b-1 p-2"
						draggable="true"
						on:dragstart={(e) => handleDragStart(e, index)}
						on:dragover={(e) => handleDragOver(e, index)}
						on:dragleave={handleDragLeave}
						on:drop={(e) => handleDrop(e, index)}
						on:dragend={handleDragEnd}
						class:dragging={draggedIndex === index}
						class:drag-over={dragOverIndex === index}
						animate:flip={{ duration: 300 }}
						in:receive|local={{ key: header.bindName }}
						out:send|local={{ key: header.bindName }}
						role="listitem"
					>
						<div class="d-flex ai-c gap-2">
							<SvgIcon icon="bars" size={12} class="text-muted cursor-grab handle" />
							<span class="t-6 fs90">{header.displayName}</span>
						</div>
						<div class="d-flex ai-c jc-c gap-2">
							<ToggleSwitch label="Visible" bind:value={header.visible} size="sm" />
							<ToggleSwitch label="Pin" bind:value={header.frozen} size="sm" />
						</div>
					</div>
				{/each}
			</div>
		</div>
	</div>
{/if}

<style>
	#scrollablePane {
		overflow-y: auto;
		min-height: 250px;
	}
	.assetDetailsPanel {
		position: absolute;
		top: 0;
		right: 0;
		width: 40%;
		min-width: 350px;
		max-width: 1000px;
		height: 100%;
		min-height: 250px;
		background-color: var(--bg-frame);
		z-index: 3;
		border-left: 3px solid var(--border-color);
	}

	.resize-handle {
		position: absolute;
		left: 0;
		top: 0;
		width: 3px;
		height: 100%;
		cursor: ew-resize;
		background: transparent;
		z-index: 3;
	}

	.resize-handle:hover {
		background-color: #2196f3;
	}

	#headerItem {
		background: var(--bg-frame);
		transition:
			transform 0.2s ease,
			opacity 0.2s ease;
		position: relative;
		transform-origin: 50% 0;
		touch-action: none;
		padding: 8px;
		border-radius: 4px;
		border: 1px solid var(--border-color);
		margin: 2px 0;
	}
	#headerItem.drag-over {
		outline: 2px solid #2196f3;
	}

	#headerItem.dragging {
		opacity: 0.7;
		background: var(--bg-frame-hover);
		transform: scale(1.02);
		box-shadow: 0 3px 6px rgba(0, 0, 0, 0.1);
		z-index: 1;
	}

	.cursor-grab {
		cursor: grab;
	}

	.cursor-grab:active {
		cursor: grabbing;
	}

	#headerItem:hover {
		background: var(--bg-frame-hover);
	}

	.handle {
		touch-action: none;
		cursor: move;
	}

	.two-column-grid {
		display: grid;
		grid-template-columns: repeat(2, 1fr);
		gap: 0.4rem;
		width: 100%;
	}

	.detail-item {
		display: flex;
		flex-direction: column;
		align-items: flex-start;
		gap: 0.1rem;
		width: 100%; /* Take full width of grid cell */
	}

	.detail-item span {
		word-break: break-word; /* Breaks long words */
		overflow-wrap: break-word; /* Ensures words break to prevent overflow */
		width: 100%; /* Take full width of parent */
	}
</style>
