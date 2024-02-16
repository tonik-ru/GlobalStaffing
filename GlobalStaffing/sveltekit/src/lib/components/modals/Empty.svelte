<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher } from 'svelte';

	export let open = false;
	export let title = '';
	export let text = '';
	export let kind: 'noaction' = 'noaction';
	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component this={Modal} bind:open {title} {...$$restProps} {kind} {text} on:close={() => dispatch('close')} on:clickclose={() => dispatch('clickclose')} on:submit>
		<slot />
	</svelte:component>
{/if}
