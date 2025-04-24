<!--
    BBA Ticket
    Developer: Nejc 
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
	import { updateGroupValues } from './TicketsGroup.svelte';
	import { validateClickableTargets } from '$lib/services/utilities/validate';

	export let title = '';
	export let className = '';
	export let onClick: any = undefined;
	export let selectable: boolean | undefined = undefined; // will allow select by click / adds active class
	export let selected = false;
	export let group: string = ''; // will allow only one selected item // removes active class from instances with same group attribute
	export let groupSelectedValue: string | number = '';
	export let value: any = '';
	export let required = false;
	export let disabled = false;
	export let disabledUnselect = false;
	export let size: '' | 'sm' | 'lg' = '';
	export let allowTextSelection = false;

	const dispatch = createEventDispatcher();

	$: if (disabledUnselect && disabled) {
		selected = false;
	}

	let ref: any;

	let hasActive = false;
	const handleSelect = async (node) => {
		if (group != '' && selectable) {
			if (selected && sharedSelectedValue === value) {
				if (!ref) return;
				ref.classList.remove('active');
				ref.setAttribute('aria-selected', '');
				sharedSelectedValue = '';
				dispatch('unselect');
				hasActive = false;
				selected = false;
				// if (!hasActive) value = undefined;
				const event = new CustomEvent(`tg-${group}`, { detail: sharedSelectedValue });
				document.dispatchEvent(event);
				return;
			}
			sharedSelectedValue = value;
			elements.forEach((el) => {
				let e: any = el;
				if (e.getAttribute('aria-label') === group) {
					if (!e) return;
					if (e.classList.contains('active')) {
						e['classList'].remove('active');
						e.setAttribute('aria-selected', '');
						if (value !== sharedSelectedValue) {
							dispatch('unselect');
						}
					}

					if (e.getAttribute('aria-valuetext') === String(sharedSelectedValue)) {
						// active = true;
						e['classList'].add('active');
						e.setAttribute('aria-selected', true);
						hasActive = true;
						selected = true;
						dispatch('select', { selectedValue: sharedSelectedValue });
					}
				}
			});

			// if (!hasActive) value = undefined;
			const event = new CustomEvent(`tg-${group}`, { detail: sharedSelectedValue });
			document.dispatchEvent(event);
		} else if (onClick !== undefined) {
			if (validateClickableTargets(node)) {
				onClick(node);
			}
		}
	};

	onMount(() => {
		updateGroupValues(`tg-${group}`, value);
		if (disabled) required = false;
		if (group != '') {
			document.addEventListener(`tg-valueChanged-${group}`, handleTicketCommunication, false);
			elements.add(ref);
			if (groupSelectedValue && groupSelectedValue === value && selectable) {
				ref.classList.add('active');
				ref.setAttribute('aria-selected', true);
				sharedSelectedValue = value;
			}
			return () => elements.delete(ref);
		}
	});

	onDestroy(() => {
		document.removeEventListener(`tg-valueChanged-${group}`, handleTicketCommunication);
		sharedSelectedValue = '';
	});

	const handleTicketCommunication = async (event: any) => {
		debugger;
		if (event) {
			let groupValue = event['detail'];
			if (value === groupValue) {
				if (!ref) return;
				ref.classList.add('active');
				ref.setAttribute('aria-selected', true);
				console.log(sharedSelectedValue);
				if (sharedSelectedValue !== value) {
					dispatch('select', { selectedValue: sharedSelectedValue });
				}
				sharedSelectedValue = value;
			} else {
				if (!ref) return;
				if (hasActive) {
					dispatch('unselect');
					hasActive = false;
				}
				ref.classList.remove('active');
				ref.setAttribute('aria-selected', false);
			}
			// value = event['detail'] ? event['detail'] : $$props.value;
			// if (!value) {
			// 	if (ref) {
			// 		ref.classList.remove('active');
			// 		ref.setAttribute('aria-selected', '');
			// 	}
			// 	dispatch('unselect');
			// 	sharedSelectedValue = value;
			// }
		}
	};

	const handleClick = (node) => {
		if (onClick && validateClickableTargets(node)) {
			node.preventDefault();
			onClick();
		}
	};

	$: if (selected) {
		if (ref) {
			ref.classList.add('active');
		}
	} else {
		if (ref) {
			ref.classList.remove('active');
		}
	}
</script>

<div
	bind:this={ref}
	class="bbTicket b-r p-3 ss w100 {className} {size}"
	class:ns={!allowTextSelection && selectable}
	class:p-3={size === '' || size === 'lg'}
	class:py-2={size === 'sm'}
	class:px-3={size === 'sm'}
	class:disabled
	class:selectable
	class:notselectable={!selectable}
	{...$$restProps}
	on:click={selectable != undefined ? (node) => handleSelect(node) : undefined}
	on:click={handleClick}
	role="button"
	tabindex="0"
	aria-valuetext={value}
	aria-label={group}
	data-required={required}
	aria-disabled={disabled || undefined}
>
	<div class="bbTC">
		{#if title != ''}
			<span class="fs120 t-6 db">{title}</span>
		{/if}
		<slot />
	</div>
</div>

<style>
	.bbTicket {
		font-weight: 400;
		border-radius: var(--border-radius);
		background: var(--bg-white);
		color: var(--text-color);
		border: 1px solid var(--border-color);
	}
	.bbTicket.selectable {
		cursor: pointer;
	}
	.bbTicket.notselectable {
		cursor: default;
	}
	.bbTicket.selectable:hover {
		background: var(--bg-default);
	}
	.bbTicket.active {
		color: var(--bg-primary-text);
		background: rgba(var(--bg-primary-rgb), 0.1);
		border: 1px solid var(--bg-primary);
		outline: 2px solid var(--bg-primary);
		outline-offset: -2px;
		color: var(--text-color);
		-webkit-text-stroke-width: 0.4px;
		-webkit-text-stroke-color: black;
	}
</style>
