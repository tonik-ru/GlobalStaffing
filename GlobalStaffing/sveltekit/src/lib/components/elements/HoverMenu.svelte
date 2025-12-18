<script lang="ts">
	import { onMount, onDestroy, createEventDispatcher } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device } from '$lib/services/utilities/general';
	import { BSCreate } from '../modals/modalHandler';
	import { BottomSheet } from '$lib/services/elements';
	import SmoothScrollbar from 'smooth-scrollbar';

	export let items: (any | { text: string; value: string | number; onClick: () => void })[] = [];
	export let selectedValue: any = undefined;
	export let selectOnClick = false;
	export let triggerClass = '';
	export let menuClass = '';
	export let itemClass = '';
	export let title = '';
	export let itemsConstructor = '';
	export let beforeOpen: any = undefined;
	export let allowReselect = true; // will to select item with same value, same item
	export let click = false; // can replace hover with click
	export let closeOnClick = true; // will close menu on item click
	export let closeOnlyOnClickOutside = false; // will close menu on click outside

	let itemTextKey = 'text',
		itemValueKey = 'value';

	let prevSelectedValue: any = undefined;

	let ref: any;
	let showMenu = false;
	let innerWidth: number, innerHeight: number;
	let refOffset;
	let refOffsetTop = 0;
	let refOffsetLeft = 0;
	let maxMenuHeight = 400;

	let clientPosition = 'right';

	// Hover state tracking
	let isHovering = false;
	let hoverTimeout: ReturnType<typeof setTimeout> | null = null;
	let mouseMoveTimeout: ReturnType<typeof setTimeout> | null = null;

	const dispatch = createEventDispatcher();
	const _BSCreate = new BSCreate();

	onMount(async () => {
		handleItemsConstructor();
	});

	onDestroy(() => {
		document.removeEventListener('click', documentClick, true);
		document.removeEventListener('mousemove', handleDocumentMouseMove);
		if (hoverTimeout) clearTimeout(hoverTimeout);
		if (mouseMoveTimeout) clearTimeout(mouseMoveTimeout);
	});

	const setSize = () => {
		if (ref) {
			refOffset = ref.getBoundingClientRect();
			refOffsetTop = refOffset.top;
			refOffsetLeft = refOffset.left;
			maxMenuHeight = innerHeight - refOffsetTop - ref.clientHeight - 30;
			if (maxMenuHeight > innerHeight * 0.8) maxMenuHeight = innerHeight * 0.8;
			if (refOffsetLeft > innerWidth / 2) {
				clientPosition = 'right';
			} else {
				clientPosition = 'left';
			}
		}
	};

	const useScrollbar = (node: any) => {
		SmoothScrollbar.init(node, {});
	};

	const openMenu = async () => {
		if (showMenu) return;

		document.addEventListener('click', documentClick, true);
		document.addEventListener('mousemove', handleDocumentMouseMove);
		if (beforeOpen) {
			await beforeOpen();
		}
		showMenu = true;
		if (!$device.desktop) {
			handleBSHandler();
		}
		setSize();
		dispatch('open');
	};

	const closeMenu = () => {
		if (!showMenu) return;

		showMenu = false;
		document.removeEventListener('click', documentClick, true);
		document.removeEventListener('mousemove', handleDocumentMouseMove);
		if (!$device.desktop) {
			handleBSHandler();
		}
	};

	const handleTriggerClick = async (e: MouseEvent) => {
		if (!click) return;

		e.stopPropagation();

		if (showMenu) {
			closeMenu();
		} else {
			await openMenu();
		}
	};

	const handleMouseEnter = () => {
		if (click) return;
		isHovering = true;
		if (hoverTimeout) clearTimeout(hoverTimeout);
		hoverTimeout = setTimeout(() => {
			if (isHovering) {
				openMenu();
			}
		}, 80);
	};

	const handleDocumentMouseMove = (event: MouseEvent) => {
		if (click || !showMenu) return;

		// Debounce the check to avoid excessive processing
		if (mouseMoveTimeout) clearTimeout(mouseMoveTimeout);
		mouseMoveTimeout = setTimeout(() => {
			checkMousePosition(event);
		}, 50);
	};

	const checkMousePosition = (event: MouseEvent) => {
		if (closeOnlyOnClickOutside) return;
		
		const target = event.target as HTMLElement;
		if (!target || !ref) return;
		const isWithinComponent = ref.contains(target) || target.closest('.litepicker') || target.classList.contains('litepicker');
		const isWithinMenuSlot = target.closest('.bbHM_menu') !== null;
		const isWithinTriggerSlot = target.closest('.bbHM_slot') !== null;
		if (!isWithinComponent && !isWithinMenuSlot && !isWithinTriggerSlot) {
			isHovering = false;
			if (hoverTimeout) clearTimeout(hoverTimeout);
			hoverTimeout = setTimeout(() => {
				if (!isHovering) {
					closeMenu();
				}
			}, 200);
		} else {
			isHovering = true;
			if (hoverTimeout) clearTimeout(hoverTimeout);
		}
	};

	const handleItemSelect = (item: any) => {
		selectedValue = item[itemValueKey];
		if (selectedValue) {
			if (!allowReselect && prevSelectedValue === selectedValue) return;
			prevSelectedValue = selectedValue;
			selectedValue = item[itemValueKey];
			dispatch('select', { selectedValue });

			if (closeOnClick) {
				isHovering = false; // Reset hover state so next hover-in works
				closeMenu();
			}
		}
		if (item.onClick) {
			item.onClick();
		}
	};

	const handleBSHandler = () => {
		if (showMenu) {
			_BSCreate.open = true;
			_BSCreate.title = title;
			_BSCreate.items = items;
			_BSCreate.itemsConstructor = itemsConstructor;
			_BSCreate.onSelect = (selectedValue: any) => handleBSItemSelect(selectedValue);
			_BSCreate.create();
		} else {
			_BSCreate.open = false;
		}
	};
	const handleBSItemSelect = (selectedValue: any) => {
		selectedValue = selectedValue;
		dispatch('select', { selectedValue });
	};

	const handleItemsConstructor = () => {
		if (itemsConstructor != '') {
			let icArr = itemsConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						itemTextKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemTextKey] == undefined) {
							itemTextKey = 'text';
						}
						break;
					case 'value':
						itemValueKey = cRepl;
						if (items.length > 0 && items[items.length - 1][itemValueKey] == undefined) {
							itemValueKey = 'value';
						}
						break;
				}
			}
		}
	};

	const documentClick = (event: MouseEvent) => {
		const target = event.target as HTMLElement;
		if (!target || !ref) return;

		// Check if click is on trigger - let handleTriggerClick handle it
		const triggerEl = ref.querySelector('.bbHM_slot');
		if (triggerEl && (triggerEl.contains(target) || target.closest('.litepicker') || target.classList.contains('litepicker'))) {
			return;
		}

		// Check if click is inside the menu - let item clicks handle themselves
		const menuEl = ref.querySelector('.bbHM_menu');
		if (menuEl && menuEl.contains(target)) {
			return;
		}

		// Click is outside - close menu
		closeMenu();
	};
</script>

<div id="bbHM" class="bbHM relative pos_{clientPosition}" bind:this={ref} on:mouseenter={handleMouseEnter} role="button" tabindex="0">
	<div
		class="bbHM_slot c-p {triggerClass}"
		on:click={handleTriggerClick}
		on:keyup={(e) => {
			if (e.key === 'Enter' && click) {
				handleTriggerClick(e);
			}
		}}
		role="button"
		tabindex="0"
	>
		<slot name="trigger" />
	</div>
	{#if showMenu}
		{#if $device.desktop}
			<div class="bbHM_menu b-r shadow-menu wfc p0 z5 absolute flex flex-col bg-white {menuClass}" in:fly={{ y: 25, duration: 200, easing: quadIn }} style="max-height:{maxMenuHeight}px">
				{#if title}
					<span class="fs110 t-6 nowrap px-3 pt-3 pb-3">{title}</span>
				{/if}
				<div class="bbHM_i overflow-y-a flex-1" use:useScrollbar>
					{#if $$slots.menu}
						<div class="p-3">
							<slot name="menu" />
						</div>
					{/if}
					{#if items.length}
						<div class="bbHM_items flex flex-col py-2" class:pt-0={title}>
							{#each items as item}
								<span
									class="bbHM_item lh-sm c-p flex flex-col items-start justify-center px-3 py-2 {item[itemValueKey] === selectedValue && selectOnClick ? 't-6 text-primary' : ''} {itemClass}"
									on:click={(e) => {
										e.stopPropagation();
										handleItemSelect(item);
									}}
									on:keyup={(e) => {
										if (e.key === 'Enter') {
											handleItemSelect(item);
										}
									}}
									role="button"
									tabindex="0"
								>
									{item[itemTextKey]}
								</span>
							{/each}
						</div>
					{/if}
				</div>
			</div>
		{/if}
	{/if}
</div>

<svelte:window bind:innerWidth bind:innerHeight />

<!-- {#if !$device.desktop}
	<BottomSheet bind:open={showMenu} {title} {items} on:select={(node) => handleBSItemSelect(node)}>
		<slot name="menu" />
	</BottomSheet>
{/if} -->
<style>
	.bbHM_menu {
		min-width: 250px;
		max-height: 80vh;
	}

	.bbHM.pos_right .bbHM_menu {
		right: 0;
		left: auto;
	}

	.bbHM_item:hover {
		font-weight: 400;
		color: var(--color-primary);
		letter-spacing: 0px;
	}
</style>
