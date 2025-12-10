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
	export let showInputOnly: boolean = false;
	export let inputSuffixSymbol: string = '';
	export let inputSize: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' = 'sm';

	let slider;
	let interacted = false;
	let inputRef;
	let showPopover = false;
	let containerRef;
	let popoverSlider;
	let sliderInitialized = false;
	let popoverSliderInitialized = false;
	let blurTimeout;
	let popoverRef;

	// Reset popover slider initialization flag when popover closes
	$: if (!showPopover && popoverSliderInitialized) {
		destroySlider(popoverSlider);
		popoverSliderInitialized = false;
	}

	onMount(() => {
		if (showInputOnly) {
			document.addEventListener('click', handleClickOutside);
		}
	});

	onDestroy(() => {
		destroySlider(slider);
		destroySlider(popoverSlider);

		if (showInputOnly) {
			document.removeEventListener('click', handleClickOutside);
		}

		clearTimeout(blurTimeout);
	});

	const handleClickOutside = (event) => {
		const t = event.target;
		if (!showPopover || containerRef.contains(t) || t.closest('.bbSliderComponent') || t.classList.contains('bbSliderComponent')) {
			return;
		}
		if (containerRef && !containerRef.contains(t)) {
			console.log(t);
			showPopover = false;
			popoverSliderInitialized = false;
		}
	};

	var formatter = new Intl.NumberFormat($accountLocale?.locale, {
		minimumFractionDigits: 2
	});

	const destroySlider = (node) => {
		if (node && node.noUiSlider) {
			try {
				node.noUiSlider.off();
				node.noUiSlider.destroy();
				if (node === slider) {
					sliderInitialized = false;
				} else if (node === popoverSlider) {
					popoverSliderInitialized = false;
				}
			} catch (e) {
				console.error('Error destroying slider:', e);
			}
		}
	};

	const initSlider = (node) => {
		if (!node) return;

		// Check if slider already initialized
		if ((node === slider && sliderInitialized) || (node === popoverSlider && popoverSliderInitialized)) {
			return;
		}

		// Destroy any existing slider on this node
		destroySlider(node);

		try {
			noUiSlider.create(node, {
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
			node.noUiSlider.on('set', handleSet);
			node.noUiSlider.on('change', handleChange);
			node.noUiSlider.on('slide', handleSlide);

			if (node === slider) {
				sliderInitialized = true;
			} else if (node === popoverSlider) {
				popoverSliderInitialized = true;
			}
		} catch (e) {
			console.error('Error initializing slider:', e);
		}
	};

	// Initialize main slider when available
	$: if (slider && !sliderInitialized && !showInputOnly) {
		setTimeout(() => {
			initSlider(slider);
		}, 0);
	}

	// Initialize popover slider when popover is shown
	$: if (showPopover && popoverSlider && !popoverSliderInitialized) {
		setTimeout(() => {
			initSlider(popoverSlider);
		}, 50);
	}

	let t1;
	const handleChange = (values) => {
		interacted = true;
		clearTimeout(t1);
		t1 = setTimeout(() => {
			values = values;
			minValue = number(values[0]) ?? 0;
			maxValue = number(values[1]) ?? 0;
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
			dispatch('set', { minValue, maxValue });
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
		const targetSlider = showInputOnly ? popoverSlider : slider;

		if (!targetSlider || (showInputOnly && !popoverSliderInitialized) || (!showInputOnly && !sliderInitialized)) {
			// Just update the value directly if no slider is available
			minValue = number(mv);
			dispatch('change', { minValue, maxValue });
			dispatch('set', { minValue, maxValue });
			return;
		}

		if (!inputMax) {
			targetSlider.noUiSlider.set([mv, maxValue], true, true);
		} else {
			if (mv <= max) {
				targetSlider.noUiSlider.set([mv, maxValue], true, true);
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

	const openPopover = () => {
		if (showInputOnly) {
			if (!showPopover) {
				// If opening the popover, reset the slider initialization flag
				popoverSliderInitialized = false;
			}
			showPopover = true;
		}

		// Select the input text when focused
		inputRef?.select();
	};

	const handleInputBlur = (event) => {
		return;
		// Use a small delay to allow for click events to trigger first
		clearTimeout(blurTimeout);
		blurTimeout = setTimeout(() => {
			// Only close popover if interacting outside both the input and popover
			const relatedTarget = event.relatedTarget;
			if (showInputOnly && showPopover) {
				// Check if the new focus target is outside both input and popover
				const isOutsidePopover = popoverRef && !popoverRef.contains(relatedTarget);
				const isOutsideInput = inputRef && inputRef !== relatedTarget;
				const isOutsideContainer = !containerRef.contains(relatedTarget);

				if (isOutsidePopover && isOutsideInput && isOutsideContainer) {
					showPopover = false;
				}
			}
		}, 150);
	};
</script>

<div class="bbSliderComponent flex items-start gap-2 {className} {showInputOnly ? 'relative' : 'pt-2'}" bind:this={containerRef} class:showInputOnly style={$$restProps.style ?? ''}>
	{#if !showInputOnly}
		<!-- Standard view with slider and optional input -->
		<div class="ns flex-1">
			<div bind:this={slider} id="slider" />
			{#if shortCuts.length > 0}
				<div class="mt-2 flex flex-1 items-center justify-between gap-1">
					{#each shortCuts as shortcut}
						<Button kind="default " className="flex-1 px-1 py-2 lh-a fs80 ha wa minW5" size="xs" text={String(shortcut)} onClick={() => handleInputInput(shortcut)} />
					{/each}
				</div>
			{/if}
		</div>

		{#if !range && showInput}
			<span class="form-control wfc flex items-center {!shortCuts.length ? 'mt--3' : 'py-2'} maxW30 relative px-2">
				<input
					class="wfc w100 fs85"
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
	{:else}
		<!-- Input-only view with popover -->
		<div class="w100 flex justify-end">
			<span class="form-control {inputSize} input-only-control w100 relative flex items-center p-2">
				<input
					class="w100 fs85"
					bind:this={inputRef}
					lang={$accountLocale?.locale}
					bind:value={minValue}
					max={inputMax ?? max}
					{min}
					type="number"
					on:focus={openPopover}
					on:blur={handleInputBlur}
					on:change={() => handleInputInput()}
				/>
				<span class="fs90" style="margin-right:1px;">
					{inputSuffixSymbol}
				</span>
			</span>

			{#if showPopover}
				<div class="popover-content shadow_l p-3" bind:this={popoverRef}>
					<div class="slider-container {showInputOnly ? 'mt-1 mb-1' : 'mt-2 mb-3'}">
						<div bind:this={popoverSlider} id="popoverSlider" class="slider-element" />
					</div>

					{#if shortCuts.length > 0}
						<div class="flex flex-1 gap-1 {showInputOnly ? 'mt-2' : 'mt-3'} items-center justify-between">
							{#each shortCuts as shortcut}
								<Button kind="default " className="flex-1 px-1 py-2 lh-a fs80 ha wa minW5" size="xs" text={String(shortcut)} onClick={() => handleInputInput(shortcut)} />
							{/each}
						</div>
					{/if}
				</div>
			{/if}
		</div>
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
		height: 3px !important;
		background: var(--bg-default) !important;
		border: none !important;
		border-radius: 9px !important;
	}
	:global(.noUi-horizontal .noUi-handle) {
		width: 15px !important;
		height: 15px !important;
		border-radius: 20px !important;
		top: -8px !important;
		right: -13px !important;
		cursor: grab !important;
		background: var(--bba-primary) !important;
		box-shadow: none !important;
	}
	:global(.noUi-handle:after, .noUi-handle:before) {
		display: none !important;
	}

	.relative {
		position: relative;
	}

	.popover-content {
		position: absolute;
		top: 100%;
		right: 0;
		left: auto;
		z-index: 100;
		background: var(--bg-frame);
		border-radius: var(--border-radius);
		margin-top: 2px;
		width: 300px;
	}

	.input-only-control {
		width: 100px;
		cursor: pointer;
	}

	.slider-container {
		width: 100%;
		min-height: 20px;
	}

	.showInputOnly .slider-container {
		min-height: 12px;
	}

	.slider-element {
		width: 100%;
		display: block;
	}

	.w100 {
		width: 100%;
	}

	.form-control input {
		color: var(--text-default);
	}
</style>
