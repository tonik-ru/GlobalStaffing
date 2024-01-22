<!--
    BBA Ticket
    Developer: Nejc 
    Example of use:
         
-->
<script context="module" lang="ts">
	const groupValues = {} as Record<string, Array<string | number>>;
	export const updateGroupValues = (group, value) => {
		const groupArray = groupValues[group];
		if (groupArray && !groupArray.includes(value)) {
			groupValues[group].push(value);
		} else {
			groupValues[group] = [value];
		}
	};
</script>

<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';

	export let id: string = '';
	export let group: string;
	export let value: any = undefined;
	export let required = false;
	export let className = '';
	export let preselectIfSingle = false;

	let ref: any;

	const dispatch = createEventDispatcher();

	const handleTicketCommunication = async (event: any) => {
		if (event) {
			value = event['detail'] ? event['detail'] : undefined;
		}
	};
	let isMounted = false;
	onMount(() => {
		document.addEventListener(`tg-${group}`, handleTicketCommunication, false);

		// if (preselectIfSingle && ref && ref.querySelectorAll(".bbTicket").length == 1) {

		// }

		isMounted = true;
	});

	onDestroy(async () => {
		document.removeEventListener(`tg-${group}`, handleTicketCommunication);
		dispatch('destroy');
	});

	let prevValue: any = 'unloaded';
	$: if (value || !value) {
		if (isMounted) {
			checkForValue();
		}
		if (groupValues && groupValues[`tg-${group}`]) {
			if (!groupValues[`tg-${group}`].includes(value as number | string)) {
				value = undefined;
			}
		}
	}
	let tmr;
	const checkForValue = async () => {
		clearInterval(tmr);
		tmr = setTimeout(() => {
			if (prevValue !== 'unloaded' && value && value !== prevValue) {
				const event = new CustomEvent(`tg-valueChanged-${group}`, { detail: value });
				document.dispatchEvent(event);
				dispatch('select');
				if (ref) ref.classList.remove('error');
			}
			/* unselect */
			if (prevValue !== 'unloaded' && prevValue && !value) {
				const event = new CustomEvent(`tg-valueChanged-${group}`, { detail: value });
				document.dispatchEvent(event);
				// dispatch('select');?????
				dispatch('unselect');
			}
			prevValue = value;
		}, 30);
	};
</script>

<div {id} class="bbTG {className}" aria-selected={value === undefined ? 'false' : value} data-required={required} bind:this={ref} data-group={group}>
	<slot />
</div>
