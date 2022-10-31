<script type="ts">
	import { BSHandler } from './modalHandler';
	import { BottomSheet } from '../../services/elements';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';

	export let className = '';

	onMount(async () => {});
</script>

<!-- {#key $BSHandler.version} -->
<BottomSheet
	parentElement="body"
	isHandler
	bind:open={$BSHandler.open}
	{className}
	bind:title={$BSHandler.title}
	bind:items={$BSHandler.items}
	bind:itemsConstructor={$BSHandler.itemsConstructor}
	on:select={$BSHandler.onSelect
		? () => {
				$BSHandler.onSelect($BSHandler.selectedValue, $BSHandler.selectedItem);
		  }
		: undefined}
	on:close={$BSHandler && $BSHandler.onClose ? $BSHandler.onClose() : undefined}
	bind:selectedValue={$BSHandler.selectedValue}
	bind:selectedItem={$BSHandler.selectedItem}
/>
<!-- {/key} -->
