<!--
    BBA Ticket
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
         
-->
<script context="module">
</script>

<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';

	export let group;
	export let value = undefined;

	const dispatch = createEventDispatcher();

	const handleTicketCommunication = async (event) => {
		if (event) {
			value = event['detail'] ? event['detail'] : undefined;
		}
	};

	onMount(() => {
		document.addEventListener(`tg-${group}`, handleTicketCommunication, false);
	});

	onDestroy(() => {
		document.removeEventListener(`tg-${group}`, handleTicketCommunication);
	});

	let prevValue: any = 'unloaded';
	$: if (value || !value) {
		if (prevValue !== 'unloaded') {
			const event = new CustomEvent(`tg-valueChanged-${group}`, { detail: value });
			document.dispatchEvent(event);
		}
		prevValue = value;
	}
</script>

<slot />
