<script lang="ts">
	import * as noUiSlider from 'nouislider/dist/nouislider.min.mjs';
	import 'nouislider/dist/nouislider.min.css';
	import { accountLocale } from '$lib/services/utilities/stores';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { Button } from '$lib/services/elements';
	import { number } from '$lib/services/utilities/format';

	const dispatch = createEventDispatcher();

	export let values: number | number[] = 0;
	export let minValue = 0;
	export let maxValue = 0;
	export let min = 0;
	export let max = 100;
	export let inputMax: number | undefined = undefined;
	export let step = 1;
	export let stepInput = 1;
	export let range: boolean;
	export let showInput: boolean = false;
	export let shortCuts: number[] = [];
	export let className: string = '';
	export let inputSuffixSymbol: string = '';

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
					return value;
				},
				to: function (value) {
					return number(formatter.format(value));
				}
			}
		});
		slider.noUiSlider.on('set', handleSet);
		slider.noUiSlider.on('change', handleChange);
		slider.noUiSlider.on('slide', handleSlide);
	};

	let t1;
	const handleChange = (values) => {
		interacted = true;
		clearTimeout(t1);
		t1 = setTimeout(() => {
			values = values;
			minValue = number(values[0]) ?? 0;
			maxValue = number(values[1]) ?? 0;
			dispatch('change', { minValue, maxValue });
			console.log('change');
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
			dispatch('set', { minValue, maxValue });
			console.log('set');
		}, 1);
		clearTimeout(t3);
		t3 = setTimeout(() => {
			interacted = false;
		}, 300);
	};

	let t4, t5;
	const handleSlide = (values) => {
		interacted = true;
		clearTimeout(t4);
		t4 = setTimeout(() => {
			values = values;
			minValue = number(values[0]) ?? 0;
			maxValue = number(values[1]) ?? 0;
			dispatch('slide', { minValue, maxValue });
		}, 0);
		clearTimeout(t5);
		t5 = setTimeout(() => {
			interacted = false;
		}, 300);
	};

	const handleInputInput = (mv?) => {
		mv = mv ?? minValue;
		if (!inputMax) {
			slider.noUiSlider.set([mv, maxValue], true, true);
		} else {
			if (mv <= max) {
				debugger;
				slider.noUiSlider.set([mv, maxValue], true, true);
			} else {
				if (mv > inputMax) {
					mv = inputMax;
					minValue = number(mv);

					dispatch('change', { minValue, maxValue });
					dispatch('set', { minValue, maxValue });
				} else {
					dispatch('change', { minValue, maxValue });
					dispatch('set', { minValue, maxValue });
				}
			}
		}
	};
</script>

<div class="d-flex gap-3 ai-s pt-2 {className}">
	<div class="flex-1 ns">
		<div bind:this={slider} id="slider" />
		{#if shortCuts.length > 0}
			<div class="d-flex flex-1 gap-1 mt-2 jc-between ai-c">
				{#each shortCuts as shortcut}
					<Button kind="default " className="flex-1 px-1 py-2 lh-a fs90 ha wa minW5" size="xs" text={String(shortcut)} onClick={() => handleInputInput(shortcut)} />
				{/each}
			</div>
		{/if}
	</div>
	{#if !range && showInput}
		<span class="form-control wfc d-flex ai-c {!shortCuts.length ? 'mt--3' : 'py-2'} p-r maxW30 px-2">
			<input
				class="wfc w100 fs90"
				bind:this={inputRef}
				lang={$accountLocale?.locale}
				bind:value={minValue}
				max={inputMax ?? max}
				{min}
				type="number"
				on:click={() => inputRef?.select()}
				on:change={() => handleInputInput()}
			/>
			{inputSuffixSymbol}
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

	:global(.noUi-horizontal) {
		height: 4px !important;
		background: var(--bg-default) !important;
		border: none !important;
		border-radius: 9px !important;
	}
	:global(.noUi-horizontal .noUi-handle) {
		width: 20px !important;
		height: 20px !important;
		border-radius: 20px !important;
		top: -10px !important;
		right: -13px !important;
		cursor: grab !important;
		background: var(--bba-primary) !important;
		box-shadow: none !important;
	}
	:global(.noUi-handle:after, .noUi-handle:before) {
		display: none !important;
	}
</style>
