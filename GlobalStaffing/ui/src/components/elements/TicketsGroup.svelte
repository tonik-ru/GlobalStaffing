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
	export let required = false;
	export let className = '';

	const dispatch = createEventDispatcher();

	const handleTicketCommunication = async (event) => {
		if (event) {
			value = event['detail'] ? event['detail'] : undefined;
		}
	};

	onMount(() => {
		document.addEventListener(`tg-${group}`, handleTicketCommunication, false);
	});

	onDestroy(async () => {
		document.removeEventListener(`tg-${group}`, handleTicketCommunication);
		dispatch('destroy');
	});

	let prevValue: any = 'unloaded';
	$: if (value || !value) {
		checkForValue();
	}

	const checkForValue = async () => {
		if (prevValue !== 'unloaded') {
			const event = new CustomEvent(`tg-valueChanged-${group}`, { detail: value });
			document.dispatchEvent(event);
			dispatch('select');
		}
		prevValue = value;
	};
</script>

<div class="bbTG {className}" data-selected={value} data-required={required}>
	<slot />
</div>
