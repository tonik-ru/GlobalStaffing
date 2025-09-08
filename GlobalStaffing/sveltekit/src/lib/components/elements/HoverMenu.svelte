<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device, hover } from '$lib/services/utilities/general';
	import { BSCreate } from '../modals/modalHandler';
	import { latestFetchStatus } from '$lib/services/utilities/stores';
	import { BottomSheet } from '$lib/services/elements';
	import SmoothScrollbar from 'smooth-scrollbar';

	export let items: any = [];
	export let selectedValue: any = undefined;
	export let triggerClass = '';
	export let menuClass = '';
	export let title = '';
	export let itemsConstructor = '';
	export let beforeOpen: any = undefined;
	export let allowReselect = true; // will to select item with same value, same item
	export let click = false; // can replace hover with click
	export let closeOnClick = true; // will close menu on click

	let itemTextKey = 'text',
		itemValueKey = 'value';

	let prevSelectedValue: any = undefined;
	let preventReopenTimeout: any = null;

	let ref: any;
	let showMenu = false;
	let mouseDown = false;
	let mouseOver = false;
	let innerWidth: number, innerHeight: number;
	let refOffset;
	let refOffsetTop = 0;
	let refOffsetLeft = 0;
	let maxMenuHeight = 400;

	let clientPosition = 'right';

	const dispatch = createEventDispatcher();
	const _BSCreate = new BSCreate();

	onMount(async () => {
		handleItemsConstructor();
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

	const showMenuFunc = async (show: boolean, ignoreLatestStatus = false) => {
		if (show && preventReopenTimeout) {
			return;
		}

		if (show) {
			document.addEventListener('click', documentClick, true);
			if (beforeOpen) {
				await beforeOpen();
			}
		}
		if (!show && $latestFetchStatus !== 200 && !ignoreLatestStatus) {
			// can prevent potential flood of triggeres if open is binded to endpoint fetch and fetch returns error, hovering error popup will close the menu
			return;
		}
		showMenu = show;
		if (!$device.desktop) {
			handleBSHandler();
		}
		setSize();
		if (showMenu) {
			dispatch('open');
		}

		if (!show) {
			document.removeEventListener('click', documentClick, true);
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
				// Force close with slight delay to ensure event processing completes
				showMenu = false;
				document.removeEventListener('click', documentClick, true);

				// Prevent immediate reopening
				clearTimeout(preventReopenTimeout);
				preventReopenTimeout = setTimeout(() => {
					preventReopenTimeout = null;
				}, 300);
			}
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

	const documentClick = (event: any) => {
		let target = event.target;
		if (target && ref && !ref.contains(target) && !target.closest('#bbHM')) {
			if (closeOnClick) {
				showMenuFunc(false, true);
			}
		}
		if (target.closest('.bbHM_slot') || target.classList.contains('bbHM_slot')) {
			if (closeOnClick) {
				setTimeout(() => {
					showMenuFunc(false, true);
				}, 100);
			}
		}
	};
</script>

<div
	id="bbHM"
	class="bbHM p-r pos_{clientPosition}"
	bind:this={ref}
	use:hover={{ enabled: !click }}
	on:in={() => showMenuFunc(true)}
	on:out={() => showMenuFunc(false)}
	on:click={click ? () => showMenuFunc(true) : undefined}
	on:keyup={(e) => {
		if (e.key === 'Enter' && click) {
			showMenuFunc(true);
		}
	}}
	role="button"
	tabindex="0"
>
	<div class="bbHM_slot c-p {triggerClass}">
		<slot name="trigger" />
	</div>
	{#if showMenu}
		{#if $device.desktop}
			<div class="bbHM_menu b-r bg-white shadow-menu wfc p0 p-a z5 d-flex flex-column {menuClass}" in:fly={{ y: 25, duration: 200, easing: quadIn }} style="max-height:{maxMenuHeight}px">
				{#if title}
					<span class="px-3 pt-3 pb-3 fs110 t-6 nowrap">{title}</span>
				{/if}
				<div class="bbHM_i overflow-y-a flex-1" use:useScrollbar>
					{#if $$slots.menu}
						<div class="px-3 mb-3">
							<slot name="menu" />
						</div>
					{/if}
					{#if items.length}
						<div class="bbHM_items d-flex flex-column py-2" class:pt-0={title}>
							{#each items as item}
								<span
									class="bbHM_item d-flex flex-column ai-s jc-c px-3 py-2 lh-sm c-p {item[itemValueKey] === selectedValue ? 't-6 text-primary' : ''}"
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
