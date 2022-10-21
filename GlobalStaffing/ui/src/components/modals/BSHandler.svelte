<script type="ts">
	import { BSHandler } from './modalHandler';
	import { BottomSheet } from '../../services/elements';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';

	export let className = '';

	onMount(async () => {});
</script>

{#if $BSHandler.open}
	{#key $BSHandler.version}
		<BottomSheet
			parentElement="body"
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
			bind:selectedItem={$BSHandler.selectedItem} />
		<!-- <svelte:component
			this={component}
			bind:open={$modalHandler.modalOpen}
			{...$$restProps}
			data={$modalHandler.modalData ? $modalHandler.modalData : undefined}
			title={$modalHandler.modalTitle ? $modalHandler.modalTitle : undefined}
			text={$modalHandler.modalText ? $modalHandler.modalText : undefined}
			html={$modalHandler.modalHTML ? $modalHandler.modalHTML : undefined}
			actionText={$modalHandler.modalActionText ? $modalHandler.modalActionText : undefined}
			caller="mh-c"
			keepOpen={!$modalHandler.modalCloseOnSubmit}
			kind={propKind || undefined}
			uniqueID={uniqueID}
			{...$modalHandler.modalProps}
			on:close={$modalHandler.modalOnClose ? $modalHandler.modalOnClose : undefined}
			on:close={() => handleClose('close')}
			on:submit={$modalHandler.modalOnSubmit ? $modalHandler.modalOnSubmit : undefined}
			on:submit={() => handleSubmit(!$modalHandler.modalCloseOnSubmit)}
			on:clickclose={() => handleClose('clickclose')}
			on:close={() => dispatch('close')} />
			 -->
	{/key}
{/if}
