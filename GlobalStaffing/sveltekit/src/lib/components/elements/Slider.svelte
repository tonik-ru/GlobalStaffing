<script lang="ts">
	import * as noUiSlider from 'nouislider/dist/nouislider.min.mjs';
	// import type { API } from 'nouislider/dist/nouislider';
	import 'nouislider/dist/nouislider.css';
	import { accountLocale } from '$lib/services/utilities/stores';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	const dispatch = createEventDispatcher();

	export let values: number | number[] = 0;
	export let minValue = 0;
	export let maxValue = 0;
	export let min = 0;
	export let max = 100;
	export let step = 1;
	export let range: boolean;
	export let showInput: boolean = false;

	let slider;
	let interacted = false;
	let inputRef;

	onMount(() => {
		if (slider) {
			initSlider(slider);
		}
	});

	onDestroy(() => {
		if (slider) {
			slider.noUiSlider.off();
		}
	});

	var formatter = new Intl.NumberFormat($accountLocale?.locale, {
		minimumFractionDigits: 2
	});

	const initSlider = (node) => {
		console.log(slider);
		noUiSlider.create(slider, {
			start: minValue,
			connect: true,
			range: {
				min: min,
				max: max
			},
			step: step,
			format: {
				from: function (value) {
					return Number(value.replace(',-', ''));
				},
				to: function (value) {
					return formatter.format(value);
				}
			}
		});
		slider.noUiSlider.on('set', handleChange);
		slider.noUiSlider.on('slide', handleSet);
	};

	let t1;
	const handleChange = (values) => {
		interacted = true;
		clearTimeout(t1);
		t1 = setTimeout(() => {
			values = values;
			minValue = values[0] ?? 0;
			maxValue = values[1] ?? 0;
			console.log(minValue);
			dispatch('change', { minValue, maxValue });
		}, 5);
		clearTimeout(t3);
		t3 = setTimeout(() => {
			interacted = false;
		}, 300);
	};

	let t2, t3;
	const handleSet = (values) => {
		interacted = true;
		clearTimeout(t2);
		t2 = setTimeout(() => {
			values = values;
			minValue = values[0] ?? 0;
			maxValue = values[1] ?? 0;
			console.log(minValue);
			dispatch('change', { minValue, maxValue });
		}, 1);
		clearTimeout(t3);
		t3 = setTimeout(() => {
			interacted = false;
		}, 300);
	};

	const handleInputInput = () => {
		slider.noUiSlider.set([minValue, maxValue]);
	};
</script>

<div class="d-flex gap-4 ai-c">
	<div class="flex-1">
		<div bind:this={slider} id="slider" />
	</div>
	{#if !range && showInput}
		<span class="form-control wfc d-flex ai-c">
			<input class="wfc" bind:this={inputRef} lang={$accountLocale?.locale} bind:value={minValue} {max} {min} type="number" on:click={() => inputRef?.select()} on:change={handleInputInput} />
			%
		</span>
	{/if}
</div>

<style>
	input {
		-moz-appearance: none;
		appearance: none;
		-webkit-appearance: none;
		border: 0 !important;
		height: auto;
		background: none !important;
	}
</style>
