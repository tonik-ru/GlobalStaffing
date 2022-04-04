<script lang="ts">
	import { Modal } from '../../services/elements';
	import _ from '../../services/utilities/languages';
	import { createEventDispatcher } from 'svelte';

	export let open = false;
	export let title = _.GetLabel('success');
	export let text = '';

	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{title}
		kind="success"
		{text}
		on:submit={() => dispatch('submit')}
		on:close={() => dispatch('close')}
		on:clickclose={() => dispatch('clickclose')} />
{/if}
