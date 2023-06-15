<script lang="ts">
	import { onMount } from 'svelte';
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { Label } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	const randomN = Math.floor(Math.random() * 10000);
	export let label: string = '',
		tip: string = '',
		className: string = '',
		componentClass: string = '',
		startDate: any = new Date(),
		endDate: any = undefined,
		maxDate: any = undefined,
		maxYear: number = 0,
		size: string = 'lg', // lg, md
		preset: string | number | null = null;

	let startPickerRef: HTMLInputElement,
		endPickerRef: HTMLInputElement,
		litePicker: Litepicker,
		startPickerId = 'startpicker-' + randomN,
		endPickerId = 'endpicker-' + randomN,
		_today = new Date(),
		currentYear = _today.getFullYear(),
		_maxYear = currentYear + maxYear, 
		_minYear = currentYear - 100,
		litePickerClass = `litepicker-${randomN}`;

	const firstDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth() - 1, 1).toLocaleDateString('en-US'),
		lastDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth(), 0).toLocaleDateString('en-US'),
		firstDayThisMonth = new Date(new Date().setDate(1)).toLocaleDateString('en-US'),
		lastDayThisMonth = new Date(new Date().setMonth(new Date().getMonth() + 1, 0)).toLocaleDateString('en-US'),
		firstDayThisYear = new Date(new Date().setMonth(0, 1)).toLocaleDateString('en-US'),
		firstDayLastYear = new Date(new Date().setMonth(-12, 1)).toLocaleDateString('en-US');

	let presets: any = {
		today: [new Date(), new Date()],
		yesterday: [new Date(new Date().setDate(_today.getDate() - 1)), new Date(new Date().setDate(_today.getDate() - 1))],
		'last 7 days': [new Date(new Date(new Date().setDate(_today.getDate() - 6)).toLocaleDateString('en-US')), new Date(new Date().toLocaleDateString('en-US'))],
		'last 30 days': [new Date(new Date(new Date().setDate(_today.getDate() - 29)).toLocaleDateString('en-US')), new Date(new Date().toLocaleDateString('en-US'))],
		'this month': [new Date(firstDayThisMonth), new Date(lastDayThisMonth)],
		'last month': [new Date(firstDayPrevMonth), new Date(lastDayPrevMonth)],
		'this year': [new Date(firstDayThisYear), new Date(_today)],
		'last year': [new Date(firstDayLastYear), new Date(new Date(firstDayThisYear).setDate(0))]
	};

	if (typeof preset == 'string') preset = preset.toLowerCase();

	const addLitePickerClass = () => {
		const style = document.createElement('style');
		style.innerHTML = `.${litePickerClass} { left: ${startPickerRef.getBoundingClientRect().left}px !important; }`;
		document.getElementsByTagName('head')[0].appendChild(style);
	}

	const addInputsCallbacks = () => {
		document.addEventListener('keyup', function(e: KeyboardEvent) {
			if (e.key === 'Tab') {
				if ((e.target as HTMLInputElement).id === startPickerId) {
					startPickerRef.click();
				} else if ((e.target as HTMLInputElement).id === endPickerId) {
					litePicker.hide();
					endPickerRef.click();
				}
			}
		});
	}

	const addPresetsCallbacks = () => {
		document.addEventListener('click', function(e: MouseEvent) {
			const innerHTML = (e.target as HTMLButtonElement).innerHTML.toLowerCase();
			
			if (innerHTML === 'today') {
				litePicker.setDateRange(presets['today'][0], presets['today'][1]);
			} else if (innerHTML === 'yesterday') {
				litePicker.setDateRange(presets['yesterday'][0], presets['yesterday'][1]);
			} else if (innerHTML === 'last 7 days') {
				litePicker.setDateRange(presets['last 7 days'][0], presets['last 7 days'][1]);
			} else if (innerHTML === 'last 30 days') {
				litePicker.setDateRange(presets['last 30 days'][0], presets['last 30 days'][1]);
			} else if (innerHTML === 'this month') {
				litePicker.setDateRange(presets['this month'][0], presets['this month'][1]);
			} else if (innerHTML === 'last month') {
				litePicker.setDateRange(presets['last month'][0], presets['last month'][1]);
			} else if (innerHTML === 'this year') {
				litePicker.setDateRange(presets['this year'][0], presets['this year'][1]);
			} else if (innerHTML === 'last year') {
				litePicker.setDateRange(presets['last year'][0], presets['last year'][1]);
			}
		});
	}

	const disableInputsKeyPress = () => {
		startPickerRef.addEventListener('keydown', function(e) {
			e.preventDefault();
			return false;
		});

		endPickerRef.addEventListener('keydown', function(e) {
			e.preventDefault();
			return false;
		});
	}

	onMount(() => {
		addLitePickerClass();
		addInputsCallbacks();
		disableInputsKeyPress();
		addPresetsCallbacks();

		const ranges = $device.mobile ? '' : 'ranges';

		litePicker = new Litepicker({
			element: startPickerRef,
			elementEnd: endPickerRef,
			format: 'M/D/YYYY',
			plugins: ['mobilefriendly', ranges],
			ranges: {
				customRanges: {
					Today: presets['today'],
					Yesterday: presets['yesterday'],
					'Last 7 Days': presets['last 7 days'],
					'Last 30 Days': presets['last 30 days'],
					'This Month': presets['this month'],
					'Last Month': presets['last month'],
					'This Year': presets['this year'],
					'Last Year': presets['last year'],
				}
			},
			startDate: _maxYear < currentYear ? _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear : startDate,
			endDate: endDate,
			autoApply: false,
			allowRepick: true,
			autoRefresh: true,
			dropdowns: {
				minYear: _minYear,
				maxYear: _maxYear,
				years: true,
				months: true
			},
			singleMode: false,
			numberOfMonths: $device.mobile ? 1 : 2,
			numberOfColumns: $device.mobile ? 1 : 2,
			maxDate,
			setup: (picker) => {
				picker.on('preselect', (date1, date2) => {
					startDate = date1;
					endDate = date2;
					picker.setDateRange(date1, date2);
				});
				picker.on('before:show', (ui) => {
					const litePicker = document.getElementsByClassName('litepicker')[0] as HTMLElement;
					if (!litePicker.classList.contains(litePickerClass)) litePicker.classList.add(litePickerClass);
				});
			}
		});

		if (preset && typeof preset != 'number' && presets[preset]) {
			litePicker.setDateRange(presets[preset][0], presets[preset][1]);
		}
		if (preset && typeof preset == 'number') {
			litePicker.setDateRange(_today, new Date(new Date().setDate(_today.getDate() + preset)).toLocaleDateString('en-US'));
		}
	});

	$: {
		if (startDate) {
			if (typeof startDate == 'object' && startDate.dateInstance) {
				startDate = startDate.dateInstance;
			}
			startDate = new Date(startDate).toLocaleDateString('en-US');
		}
		if (endDate) {
			if (typeof endDate == 'object' && endDate.dateInstance) {
				endDate = endDate.dateInstance;
			}
			endDate = new Date(endDate).toLocaleDateString('en-US');
		}
	}
</script>

<!-- svelte-ignore a11y-no-noninteractive-tabindex -->
<div tabindex="0" class="bbDaterange d-flex flex-column {className} ">
	{#if label}
		<Label text={label} {tip} />
	{/if}
	<div class="d-flex flex-row jc-c ai-c b-1 b-r bg-white gap-2">
		<input id={startPickerId} tabindex="0" class="daterange-input form-control b-0 {componentClass} {size}" bind:this={startPickerRef} bind:value={startDate} />
		<span class="bg-white">-</span>
		<input id={endPickerId} tabindex="0" class="daterange-input form-control b-0 {componentClass} {size}" bind:this={endPickerRef} bind:value={endDate} />
	</div>
</div>

<style>
	:root {
		--litepicker-is-start-color-bg: var(--bs-blue) !important;
		--litepicker-is-end-color-bg: var(--bs-blue) !important;
		--litepicker-button-apply-color-bg: var(--bs-blue) !important;
		--litepicker-button-cancel-color: var(--text-color) !important;
		--litepicker-button-cancel-color-bg: var(--bg-default) !important;
		--litepicker-is-today-color: var(--litepicker-day-color) !important;
	}

	.bbDaterange {
		position: relative;
	}

	input {
		text-align: center;
	}

	input:focus {
		outline: 2px solid var(--bba-primary);
	}

	:global(.litepicker) {
		font-family: inherit;
	}

	:global(.litepicker .container__footer) {
		display: none !important;
	}	

	@-moz-document url-prefix() {
		:global(.litepicker .container__months .month-item-header div) {
			display: flex;
		}
	}
	:global(.litepicker[data-plugins*='ranges'] > .container__main > .container__predefined-ranges) {
		width: 100px !important;
	}

	:global(.litepicker[data-plugins*='ranges'] > .container__main > .container__predefined-ranges) {
		width: 140px !important;
		padding-left: 20px;
		padding-top: 15px;
		background-color: #f5f5f5;
	}

	:global(.litepicker[data-plugins*='ranges'][data-ranges-position='left'] > .container__main > .container__predefined-ranges button) {
		cursor: pointer;
		font-weight: 600;
		color: #6e7178;
		padding: 4px;
	}

	:global(.litepicker .container__months .month-item-header div > .month-item-year) {
		font-weight: bold;
	}

	:global(.litepicker .container__days .day-item.is-today) {
		background-color: var(--litepicker-is-in-range-color);
	}
</style>
