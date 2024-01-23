<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';
	import { Ticket, TicketsGroup } from '$lib/services/elements';

	const randomN = Math.floor(Math.random() * 10000);

	export let group: string = randomN.toString();
	export let id: string = `BBTGrid-${randomN}`;
	export let className: string = '';
	export let itemsMode: 'row' | 'column' = 'row';
</script>

<div class="BBTGrid">
	<TicketsGroup {id} {group} className="d-flex flex-column gap-1 {className} im-{itemsMode}">
		<slot />
	</TicketsGroup>
</div>

<style>
	:global(.BBTGrid .bbTicket) {
		box-shadow: none !important;
	}

	/* :global(.BBTGrid .bbTicket > *) {
		display: flex !important;
		align-items: start !important;
		gap: 15px;
	}

	:global(.BBTGrid .im-column .bbTicket > *) {
		flex-direction: column !important;
	}

	:global(.BBTGrid .im-row .bbTicket > *) {
		flex-direction: row !important;
	} */
</style>
