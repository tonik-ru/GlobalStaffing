<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher } from 'svelte';

	export let open = false;

	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component this={Modal} bind:open {...$$restProps} kind="iframe" on:submit={() => dispatch('submit')} on:close={() => dispatch('close')} on:clickclose={() => dispatch('clickclose')} />
{/if}
