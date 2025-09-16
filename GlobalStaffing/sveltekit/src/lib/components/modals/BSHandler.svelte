<script context="module" lang="ts">
	import { writable } from 'svelte/store';

	const closeHandlers = writable<Function[]>([]);
	export function onBSClose(handler) {
		closeHandlers.update((handlers) => [...handlers, handler]);
		return () => {
			closeHandlers.update((handlers) => handlers.filter((h) => h !== handler));
		};
	}

	const openHandlers = writable<Function[]>([]);
	export function onBSOpen(handler) {
		openHandlers.update((handlers) => [...handlers, handler]);
		return () => {
			openHandlers.update((handlers) => handlers.filter((h) => h !== handler));
		};
	}
</script>

<script lang="ts">
	import { BSHandlerStore } from './modalHandler';
	import { BottomSheet } from '$lib/services/elements';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';

	export let className = '';

	onMount(async () => {});

	onDestroy(async () => {
		closeHandlers.set([]);
	});

	const handleBSClose = () => {
		if ($BSHandlerStore && $BSHandlerStore.onClose) {
			$BSHandlerStore.onClose();
		} else {
			return undefined;
		}

		$closeHandlers.forEach((handler) => handler());
		// Clear handlers afterward if needed
		// closeHandlers.set([]);
	};

	const handleBSOpen = () => {
		$openHandlers.forEach((handler) => handler());
	};
</script>

<!-- {#key $BSHandler.version} -->
<BottomSheet
	parentElement="body"
	isHandler
	bind:open={$BSHandlerStore.open}
	{className}
	bind:title={$BSHandlerStore.title}
	bind:items={$BSHandlerStore.items}
	bind:itemsConstructor={$BSHandlerStore.itemsConstructor}
	on:select={$BSHandlerStore.onSelect
		? () => {
				$BSHandlerStore.onSelect($BSHandlerStore.selectedValue, $BSHandlerStore.selectedItem);
			}
		: undefined}
	on:close={handleBSClose}
	on:open={handleBSOpen}
	on:click
	on:keyup
	bind:selectedValue={$BSHandlerStore.selectedValue}
	bind:selectedItem={$BSHandlerStore.selectedItem}
/>
<!-- {/key} -->
