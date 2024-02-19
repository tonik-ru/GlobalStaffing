<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { createEventDispatcher, onDestroy } from 'svelte';
	import { Label, Ticket, TicketsGroup } from '$lib/services/elements';

	export let id = 0;
	export let open = false;
	export let title = '';
	export let text = '';
	export let kind: 'warning' = 'warning';
	const dispatch = createEventDispatcher();
</script>

{#if open}
	<Modal bind:open {title} {...$$restProps} {kind} {text} on:close={() => dispatch('close')} on:clickclose={() => dispatch('clickclose')} on:submit>
		<slot />
	</Modal>
{/if}
