<!--
    BBA ToggleSwitch
    Developer: 
    Example of use:
		<ToggleSwitch bind:checked />
       
-->
<script lang="ts">
	//import { onDestroy } from "svelte";
	import Tip from './Tip.svelte';
	import SvgIcon from './SvgIcon.svelte';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';

	export let label: string = '',
		subText: string = '',
		checked: boolean = false,
		value: number | string = 0, // 0 or 1
		disabled: boolean = false,
		disabledGrayscale: boolean = true,
		className = '',
		labelClass = '',
		required: boolean = false,
		labelGap = 2,
		tip: string | undefined = undefined,
		size: '' | 'sm' | 'xs' = '', //sm
		icon: string | undefined = undefined,
		iconSize: number | undefined = undefined,
		iconClassName: string | undefined = undefined,
		onDestroySetCheckedTo: undefined | boolean = undefined;

	let ref: any,
		randomN = Math.floor(Math.random() * 10000);
	const dispatch = createEventDispatcher();

	onMount(async () => {
		if ((value && value !== '0' && value !== 0) || checked) {
			checked = true;
		} else {
			checked = false;
		}
	});

	onDestroy(async () => {
		if (onDestroySetCheckedTo !== undefined) {
			checked = onDestroySetCheckedTo;
		}
	});

	const handleChange = () => {
		if (!ref) return;
		if (ref.checked) {
			ref.closest('.bbToggleSwitch').classList.remove('error');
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

<div class="bbToggleSwitch checkbox switcher flex {className} {size}" class:c-p={!disabled} {...$$restProps} aria-disabled={disabled} aria-checked={checked} data-required={required}>
	<label
		for="switch{randomN}"
		class="inline-flex flex-row gap-{labelGap} items-center {labelClass}"
		class:c-p={!disabled}
		class:disabled={disabled && disabledGrayscale}
		class:disabled-alt={disabled && !disabledGrayscale}
	>
		<input type="checkbox" bind:this={ref} id="switch{randomN}" bind:checked {disabled} on:change={handleChange} />
		<span><small /></span>
		{#if label}
			<span class="flex flex-col">
				<span class="{tip ? 'flex flex-row items-center gap-1' : ''} ns lh-1">
					<span class="flex flex-row items-center gap-1">
						{#if icon}
							<SvgIcon {icon} size={iconSize} className={iconClassName} />
						{/if}
						{label}
						{#if tip}
							<Tip title={label} text={tip} />
						{/if}
					</span>
				</span>
				{#if subText}
					<span class="fs80 text-muted lh-sm">
						{subText}
					</span>
				{/if}
			</span>
		{/if}
		<slot />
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
		background: var(--bg-default);
		border: 2px solid var(--border-color);
		border-radius: 50px;
		transition: all 0.18s ease-in-out;
	}

	html[data-theme='dark'] div.checkbox.switcher label input + span,
	html[data-theme='dark'] div.radio.switcher label input + span {
		background: none;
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
		background: #71c462 !important;
		border-color: #71c462;
	}
	div.checkbox.switcher label input:checked + span small,
	div.radio.switcher label input:checked + span small {
		left: 47%;
	}

	.bbToggleSwitch.sm {
		zoom: 0.8;
	}
	.bbToggleSwitch.xs {
		zoom: 0.6;
	}
</style>
