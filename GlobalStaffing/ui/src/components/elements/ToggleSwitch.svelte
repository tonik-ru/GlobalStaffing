<!--
    BBA ToggleSwitch
    Developer: Kawsar Ahmed
    Example of use:
		<ToggleSwitch bind:checked />
       
-->
<script lang="ts">
	//import { onDestroy } from "svelte";
	import { Tip } from '../../services/elements';
	import { createEventDispatcher, onMount } from 'svelte';

	export let label: string = '';
	export let subText: string = '';
	export let checked: boolean = false;
	export let value: number | string = 0; // 0 or 1
	export let disabled: boolean = false;
	export let className = '';
	export let tip = undefined;
	export let size = ''; //sm

	let ref;
	let randomN = Math.floor(Math.random() * 10000);
	const dispatch = createEventDispatcher();

	onMount(async () => {
		if ((value && value !== '0' && value !== 0) || checked) {
			checked = true;
		} else {
			checked = false;
		}
	});

	const handleChange = () => {
		if (!ref) return;
		if (ref.checked) {
			value = 1;
			dispatch('check');
		} else {
			value = 0;
			dispatch('uncheck');
		}
		dispatch('change');
	};
	// onDestroy(() => {
	// 	value = false;
	// });
</script>

<div class="bbToggleSwitch checkbox switcher {className} {size}" class:c-p={!disabled}>
	<label for="switch{randomN}" class="d-inline-flex flex-row gap-2 align-items-center" class:c-p={!disabled} class:disabled>
		<input type="checkbox" bind:this={ref} id="switch{randomN}" bind:checked {disabled} on:change={handleChange} />
		<span><small /></span>
		{#if label}
			<span class="{tip ? 'd-flex flex-row gap-1 align-items-center' : ''} ns lh-1">
				<span class="d-flex flex-row gap-1 align-items-center">
					{label}
					{#if tip}
						<Tip title={label} text={tip} />
					{/if}
				</span>
				{#if subText}
					<span class="fs80 text-muted lh-1">
						{subText}
					</span>
				{/if}
			</span>
		{/if}
	</label>
</div>

<style>
	div.checkbox.switcher label *,
	div.radio.switcher label * {
		vertical-align: middle;
	}
	div.checkbox.switcher label input,
	div.radio.switcher label input {
		display: none;
	}
	div.checkbox.switcher label input + span,
	div.radio.switcher label input + span {
		position: relative;
		display: inline-block;
		/* margin-right: 10px; */
		width: 42px;
		height: 24px;
		background: var(--border-color);
		border: 1px solid var(--border-color);
		border-radius: 50px;
		transition: all 0.18s ease-in-out;
	}
	div.checkbox.switcher label input + span small,
	div.radio.switcher label input + span small {
		position: absolute;
		display: block;
		height: 90%;
		left: 1px;
		top: 1px;
		background: var(--bg-white);
		border-radius: 50%;
		transition: all 0.18s ease-in-out;
		width: 50%;
	}
	div.checkbox.switcher label input:checked + span,
	div.radio.switcher label input:checked + span {
		background: #71c462;
		border-color: #71c462;
	}
	div.checkbox.switcher label input:checked + span small,
	div.radio.switcher label input:checked + span small {
		left: 47%;
	}

	.bbToggleSwitch.sm {
		zoom: 0.8;
	}
</style>
