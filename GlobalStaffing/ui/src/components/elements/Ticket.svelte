<!--
    BBA Ticket
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
         <Ticket title={company["company"]} className="mb-3" value={company["id"]} selectable group="a1" on:select={handleTicket} onClick=...>
            <slot/>...
        </Ticket>
-->
<script context="module">
	const elements = new Set();
	let sharedSelectedValue = '';
</script>

<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';

	export let title = '';
	export let className = '';
	export let onClick: any = [];
	export let selectable = undefined; // will allow select by click / adds active class
	export let group = ''; // will allow only one selected item // removes active class from instances with same group attribute
	export let value = '';
	export let required = false;
	// export let selectedValue = undefined;

	const dispatch = createEventDispatcher();

	let ref;
	// let active = false;

	const handleSelect = async () => {
		if (group != '') {
			if (sharedSelectedValue == value) {
				// active = false;
				if (!ref) return;
				ref.classList.remove('active');
				ref.setAttribute('aria-selected', '');
				sharedSelectedValue = '';
				// elements.forEach((el) => {
				// 	let e: any = el;
				// 	if (e.getAttribute('aria-label') == group) {
				// 		el['dataset'].group = '';
				// 	}
				// });
				// dispatch('select', { selectedValue: undefined });
				dispatch('unselect');
				return;
			}
			sharedSelectedValue = value;
			// active = false;
			elements.forEach((el) => {
				let e: any = el;
				if (e.getAttribute('aria-label') == group) {
					if (!e) return;
					e.setAttribute('aria-selected', '');
					// e['dataset'].group = sharedSelectedValue;
					e['classList'].remove('active');
					if (e.getAttribute('aria-valuetext') == sharedSelectedValue) {
						// active = true;
						e['classList'].add('active');
						e.setAttribute('aria-selected', true);
						dispatch('select', { selectedValue: sharedSelectedValue });
					}
				}
			});
			// selectedValue = value;
		}
	};

	onMount(() => {
		if (group != '') {
			elements.add(ref);
			return () => elements.delete(ref);
		}
	});

	onDestroy(() => {
		sharedSelectedValue = '';
	});
</script>

<div
	bind:this={ref}
	class="bbTicket bg-white b-r p-3 ss w100 {className} msn m-b-1"
	{...$$restProps}
	on:click={selectable != undefined ? handleSelect() : undefined}
	on:click|preventDefault={onClick}
	aria-valuetext={value}
	aria-label={group != '' ? group : undefined}
	aria-required={required}>
	<div class="bbTC">
		{#if title != ''}
			<span class="fs120 t-6 db">{title}</span>
		{/if}
		<slot />
	</div>
</div>

<style>
	.bbTicket {
		box-shadow: var(--shadow-ticket);
		border: 2px solid transparent;
		cursor: pointer;
	}
	.bbTicket:hover,
	.bbTicket.active {
		border-color: var(--ticket-border-hover);
	}
	.bbTicket.active {
		background-color: #f9fffb !important;
	}
</style>
