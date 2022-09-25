<script lang="ts">
	import { onMount, createEventDispatcher } from 'svelte';
	import { fly } from 'svelte/transition';
	import { quadIn } from 'svelte/easing';
	import { device, hover } from '../../services/utilities/general';
	import { BSCreate } from '../modals/modalHandler';
	import { BottomSheet } from '../../services/elements';
	import SmoothScrollbar from 'smooth-scrollbar';

	export let items = [];
	export let selectedValue = undefined;
	export let triggerClass = '';
	export let menuClass = '';
	export let title = '';

	let itemTextKey = 'text',
		itemValueKey = 'value';

	let showMenu = false;
	let mouseDown = false;
	let mouseOver = false;

	const dispatch = createEventDispatcher();
	const _BSCreate = new BSCreate();

	onMount(async () => {});

	const useScrollbar = (node) => {
		SmoothScrollbar.init(node, {});
	};

	const showMenuFunc = (answer) => {
		showMenu = answer;
		if (items.length && !$device.desktop) {
			handleBSHandler();
		}
	};

	const handleBSHandler = () => {
		if (showMenu) {
			_BSCreate.open = true;
			_BSCreate.items = items;
			_BSCreate.onSelect = (selectedValue) => handleBSItemSelect(selectedValue);
			_BSCreate.create();
		} else {
			_BSCreate.open = false;
		}
	};

	const handleBSItemSelect = (selectedValue) => {
		selectedValue = selectedValue;
		dispatch('select', { detail: { selectedValue } });
	};
</script>

<div id="bbHM" class="bbHM p-r" use:hover={showMenuFunc}>
	<div class="bbHM_slot c-p {triggerClass}">
		<slot name="trigger" />
	</div>
	{#if showMenu}
		{#if $device.desktop}
			<div class="bbHM_menu b-r bg-white shadow-menu p0 p-a z5 {menuClass}" in:fly={{ y: 25, duration: 200, easing: quadIn }} use:useScrollbar>
				<slot name="menu" />
			</div>
		{/if}
	{/if}
</div>

<!-- {#if !$device.desktop}
	<BottomSheet bind:open={showMenu} {title} {items} on:select={(node) => handleBSItemSelect(node)}>
		<slot name="menu" />
	</BottomSheet>
{/if} -->
