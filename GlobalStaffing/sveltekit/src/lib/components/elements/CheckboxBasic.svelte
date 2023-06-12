<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { tick } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbCB-' + randomN;
	export let text = '';
	export let checked = false;
	export let size = 20;

	const dispatch = createEventDispatcher();

	const handleSelect = () => {
		if (checked) {
			dispatch('check');
		} else {
			dispatch('uncheck');
		}
		dispatch('change');
	};

	// taking this handleclick approach because SHIFT+CLICK not working in Firefox
	const handleClickChange = async () => {
		setTimeout(async () => {
			await tick();
			checked = !checked;
			handleSelect();
		}, 10);
	};
</script>

<label {id} class="bbCB_b" style={!text ? `width:${size}px; height:${size}px` : ''} on:click|preventDefault|stopPropagation={handleClickChange}>
	{text}
	<input type="checkbox" bind:checked />
	<span class="checkmark" style="width:{size}px; height:{size}px" />
</label>

<style>
	/* Customize the label (the container) */
	.bbCB_b {
		display: block;
		position: relative;
		cursor: pointer;
		-webkit-user-select: none;
		-moz-user-select: none;
		-ms-user-select: none;
		user-select: none;
	}

	/* Hide the browser's default checkbox */
	.bbCB_b input {
		position: absolute;
		opacity: 0;
		cursor: pointer;
		height: 0;
		width: 0;
	}

	/* Create a custom checkbox */
	.checkmark {
		position: absolute;
		top: 0;
		left: 0;
		background-color: var(--bg-white);
		border: 1px solid var(--border-color);
		border-radius: var(--border-radius);
	}

	/* On mouse-over, add a grey background color */
	.bbCB_b:hover input ~ .checkmark {
		background-color: var(--bg-default);
	}

	/* When the checkbox is checked, add a blue background */
	.bbCB_b input:checked ~ .checkmark {
		background-color: var(--bg-primary);
		border-color: var(--bg-primary);
	}

	/* Create the checkmark/indicator (hidden when not checked) */
	.checkmark:after {
		content: '';
		position: absolute;
		display: none;
	}

	/* Show the checkmark when checked */
	.bbCB_b input:checked ~ .checkmark:after {
		display: block;
	}

	/* Style the checkmark/indicator */
	.bbCB_b .checkmark:after {
		top: calc(50% - 5px);
		left: calc(50% - 2.5px);
		width: 5px;
		height: 10px;
		border: solid var(--bg-primary-text);
		border-width: 0 3px 3px 0;
		-webkit-transform: rotate(45deg);
		-ms-transform: rotate(45deg);
		transform: rotate(45deg);
	}
</style>
