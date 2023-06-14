<script lang="ts">
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { onMount } from 'svelte';
	import { Label } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	let randomN = Math.floor(Math.random() * 10000);
	export let label: string = '',
		tip: string = '',
		className: string = '',
		componentClass: string = '',
		startDate: any = null,
		endDate: any = null,
		maxDate: any = undefined,
		maxYear: number = 0,
		size: string = 'lg', // lg, md
		preset: string | number | null = null;

	let refFrom: HTMLInputElement,
		refTo: HTMLInputElement,
		highlighterRef: any = null,
		picker: Litepicker | null = null,
		startDateSelected = false,
		id = 'datepicker-' + randomN,
		highlighterId = id + '-highlighter',
		_startDate = '000',
		_endDate = null,
		_today = new Date(),
		currentYear = _today.getFullYear(),
		_maxYear = currentYear + maxYear,
		_minYear = currentYear - 100;

	const firstDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth() - 1, 1).toLocaleDateString('en-US'),
		lastDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth(), 0).toLocaleDateString('en-US'),
		firstDayThisMonth = new Date(new Date().setDate(1)).toLocaleDateString('en-US'),
		lastDayThisMonth = new Date(new Date().setMonth(new Date().getMonth() + 1, 0)).toLocaleDateString('en-US'),
		firstDayThisYear = new Date(new Date().setMonth(0, 1)).toLocaleDateString('en-US'),
		firstDayLastYear = new Date(new Date().setMonth(-12, 1)).toLocaleDateString('en-US');

	let presets: any = {
		today: _today,
		yesterday: new Date(new Date().setDate(_today.getDate() - 1)).toLocaleDateString('en-US'),
		'last 7 days': [new Date(new Date().setDate(_today.getDate() - 6)).toLocaleDateString('en-US'), new Date().toLocaleDateString('en-US')],
		'last 30 days': [new Date(new Date().setDate(_today.getDate() - 29)).toLocaleDateString('en-US'), new Date().toLocaleDateString('en-US')],
		'this month': [firstDayThisMonth, lastDayThisMonth],
		'last month': [firstDayPrevMonth, lastDayPrevMonth],
		'this year': [firstDayThisYear, _today],
		'last year': [firstDayLastYear, firstDayThisYear]
	};

	if (_maxYear < currentYear) {
		_startDate = _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear;
	}

	if (typeof preset == 'string') preset = preset.toLowerCase();

	onMount(() => {
		let range = $device.mobile ? '' : 'ranges';
		// removing left side ranges for mobile

		_startDate = startDate;
		_endDate = endDate;
		// debugger;
		picker = new Litepicker({
			element: refFrom,
			elementEnd: refTo,
			format: 'MM/DD/YYYY',
			plugins: ['mobilefriendly', 'ranges'],
			ranges: {
				customRanges: {
					Today: [new Date(), new Date()],
					Yesterday: [new Date(new Date().setDate(_today.getDate() - 1)), new Date(new Date().setDate(_today.getDate() - 1))],
					'Last 7 Days': [new Date(new Date(new Date().setDate(_today.getDate() - 29)).toLocaleDateString('en-US')), new Date(new Date().toLocaleDateString('en-US'))],
					'Last 30 Days': [new Date(new Date(new Date().setDate(_today.getDate() - 29)).toLocaleDateString('en-US')), new Date(new Date().toLocaleDateString('en-US'))],
					'This Month': [new Date(firstDayThisMonth), new Date(lastDayThisMonth)],
					'Last Month': [new Date(firstDayPrevMonth), new Date(lastDayPrevMonth)],
					'This Year': [new Date(firstDayThisYear), new Date(_today)],
					'Last Year': [new Date(firstDayLastYear), new Date(new Date(firstDayThisYear).setDate(0))]
				}
			},
			startDate: _startDate ? _startDate : _today,
			endDate: _endDate ? _endDate : undefined,
			autoApply: true,
			allowRepick: true,

			autoRefresh: true,
			dropdowns: {
				minYear: _minYear,
				maxYear: _maxYear,
				years: true,
				months: true
			},
			singleMode: false,
			numberOfMonths: 2,
			numberOfColumns: 2,
			maxDate,
			setup: (picker) => {
				// picker.on('preselect', (date1, date2) => {
				// 	if ($device.desktop) {
				// 		if (startDateSelected) {
				// 			startDateSelected = false;
				// 			changeHighlighterText();
				// 		} else if (date2 === undefined) {
				// 			picker.setDateRange(startDate, date1);
				// 			picker.hide();
				// 		}
				// 	}
				// });
				picker.on('selected', (date1, date2) => {
					startDate = date1;
					endDate = date2;
				});
			}
		});

		if (preset && typeof preset != 'number' && presets[preset]) {
			picker.setDateRange(presets[preset][0], presets[preset][1]);
		}
		if (preset && typeof preset == 'number') {
			picker.setDateRange(_today, new Date(new Date().setDate(_today.getDate() + preset)).toLocaleDateString('en-US'));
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

	// const handleFocus = () => {
	// 	if ($device.desktop) {
	// 		ref.setSelectionRange(0, 0);
	// 		ref.focus();
	// 		handleMouseUp();
	// 		// if (picker && !picker.isShowning()) ref.click(); // yangqs
	// 	}
	// };

	// const handleKeyDown = (event: any) => {
	// 	if ($device.desktop && event.key == 'Tab') {
	// 		if (picker) picker.hide();
	// 	}
	// };

	// const handleMouseUp = () => {
	// 	if ($device.desktop) {
	// 		if (ref.selectionEnd < ref.value.indexOf('-')) {
	// 			startDateSelected = true;
	// 		} else {
	// 			startDateSelected = false;
	// 		}
	// 		changeHighlighterText();
	// 	}
	// 	// if (picker) {
	// 	// 	let startD = ref.value.split('-')[0].trim();
	// 	// 	let endD = ref.value.split('-')[1].trim();
	// 	// }
	// };

	// const changeHighlighterText = (highlight = true) => {
	// 	if (highlight) {
	// 		const value = ref.value;
	// 		const hypenIndex = value.indexOf('-');
	// 		if (startDateSelected) {
	// 			// highlighterRef.innerHTML = value.substring(0, hypenIndex - 1);
	// 			highlighterRef.style.left = '16px';
	// 		} else {
	// 			// highlighterRef.innerHTML = value.substring(hypenIndex + 1);
	// 			highlighterRef.style.left = '102px';
	// 		}
	// 		highlighterRef.style.display = 'flex';
	// 	} else {
	// 		// highlighterRef.innerHTML = '';
	// 		highlighterRef.style.display = 'none';
	// 	}
	// };
</script>

<!-- svelte-ignore a11y-no-noninteractive-tabindex -->
<div tabindex="0" class="bbDaterange d-flex flex-column {className} ">
	{#if label}
		<Label text={label} {tip} />
	{/if}
	<div class="d-flex flex-row jc-c ai-c b-1 b-r bg-white gap-2">
		<input {id} tabindex="0" class="daterange-input form-control b-0 {componentClass} {size}" bind:this={refFrom} bind:value={startDate} />
		<span class="bg-white">-</span>
		<input {id} tabindex="0" class="daterange-input form-control b-0 {componentClass} {size}" bind:this={refTo} bind:value={endDate} />
	</div>
	<!-- <div id={highlighterId} class="daterange-highlighter b-r {componentClass}" bind:this={highlighterRef} /> -->
</div>

<style>
	/* Theming */
	.bbDaterange {
		position: relative;
	}
	:root {
		--litepicker-is-start-color-bg: var(--bs-blue) !important;
		--litepicker-is-end-color-bg: var(--bs-blue) !important;
		--litepicker-button-apply-color-bg: var(--bs-blue) !important;
		--litepicker-button-cancel-color: var(--text-color) !important;
		--litepicker-button-cancel-color-bg: var(--bg-default) !important;
		--litepicker-is-today-color: var(--litepicker-day-color) !important;
	}

	input:focus {
		outline: 2px solid var(--bba-primary);
	}

	:global(.litepicker) {
		font-family: inherit;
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

	:global(.litepicker .container__footer) {
		background-color: var(--litepicker-container-months-color-bg) !important;
		margin: 0 !important;
		box-shadow: 0px 3px 3px 0px var(--litepicker-footer-box-shadow-color);
	}
</style>
