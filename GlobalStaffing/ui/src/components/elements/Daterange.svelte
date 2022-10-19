<!--
    BBA Daterange Picker
    Developer: Kawsar Ahmed
    Example of use:
        <Daterange maxYear={12} label="From Date" />
-->
<script lang="ts">
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { onMount } from 'svelte';
	import { Label } from '../../services/elements';
	import { device } from '../../services/utilities/general';

	let randomN = Math.floor(Math.random() * 10000);
	export let label: string = '',
		tip: string = '',
		className: string = '',
		componentClass: string = '',
		startDate = null,
		endDate = null,
		maxDate = undefined,
		maxYear: number = 0,
		size: string = 'lg', // lg, md
		preset: string | number = null;

	let ref = null,
		highlighterRef = null,
		picker = null,
		startDateSelected = false,
		id = 'datepicker-' + randomN,
		highlighterId = id + '-highlighter',
		_startDate = null,
		_endDate = null,
		_today = new Date(),
		currentYear = _today.getFullYear(),
		_maxYear = currentYear + maxYear,
		_minYear = currentYear - 100;

	const firstDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth() - 1, 1).toLocaleDateString('en-US'),
		lastDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth(), 0).toLocaleDateString('en-US'),
		firstDayThisMonth = new Date(new Date().setDate(1)).toLocaleDateString('en-US'),
		lastDayThisMonth = new Date(new Date().setMonth(new Date().getMonth() + 1, 0)).toLocaleDateString('en-US');

	let presets: object = {
		today: _today,
		yesterday: new Date(new Date().setDate(_today.getDate() - 1)).toLocaleDateString('en-US'),
		'last 7 days': [new Date(new Date().setDate(_today.getDate() - 6)).toLocaleDateString('en-US'), new Date().toLocaleDateString('en-US')],
		'last 30 days': [new Date(new Date().setDate(_today.getDate() - 29)).toLocaleDateString('en-US'), new Date().toLocaleDateString('en-US')],
		'this month': [firstDayThisMonth, lastDayThisMonth],
		'last month': [firstDayPrevMonth, lastDayPrevMonth],
	};

	if (_maxYear < currentYear) {
		_startDate = _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear;
	}

	if (typeof preset == 'string') preset = preset.toLowerCase();

	onMount(() => {
		if (ref) {
			let range = $device.mobile ? '' : 'ranges';
			// removing left side ranges for mobile

			_startDate = startDate;
			_endDate = endDate;
			// debugger;

			picker = new Litepicker({
				element: document.getElementById(id),
				format: 'MM/DD/YYYY',
				plugins: ['mobilefriendly', range],
				startDate: _startDate ? _startDate : _today,
				endDate: _endDate ? _endDate : undefined,
				autoApply: true,
				dropdowns: {
					minYear: _minYear,
					maxYear: _maxYear,
					years: true,
					months: true,
				},
				singleMode: false,
				numberOfMonths: $device.desktop ? 2 : 1,
				numberOfColumns: $device.desktop ? 2 : 1,
				maxDate,
				setup: (picker) => {
					picker.on('preselect', (date1, date2) => {
						picker.hide();
						if (startDateSelected) {
							picker.setDateRange(date1, endDate);
						} else {
							picker.setDateRange(startDate, date1);
						}
						
  					});
					picker.on('selected', (date1, date2) => {
						startDate = date1;
						endDate = date2;
						changeHighlighterText(false);
					});
				},
			});
			if (preset && typeof preset != 'number' && presets[preset]) {
				picker.setDateRange(presets[preset][0], presets[preset][1]);
			}
			if (preset && typeof preset == 'number') {
				picker.setDateRange(_today, new Date(new Date().setDate(_today.getDate() + preset)).toLocaleDateString('en-US'));
			}

			// set width, height of highlighter element
			highlighterRef.innerHTML = ref.value;
			highlighterRef.style.width = ref.offsetWidth + 'px';
			highlighterRef.style.height = ref.offsetHeight + 'px';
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

	const handleKeyDown = (event) => {
		if (event.key == 'Tab') {
			if (picker) picker.hide();
		}
	};

	const handleMouseUp = () => {
		if (ref.selectionEnd < ref.value.indexOf('-')) {
			startDateSelected = true;
		} else {
			startDateSelected = false;
		}
		changeHighlighterText();
	}

	const changeHighlighterText = (highlight = true) => {
		const value = ref.value;

		if (highlight) {
			const hypenIndex = value.indexOf('-');
			let str = '';
			if (startDateSelected) {
				str += `<span>${value.substring(0, hypenIndex - 1)}</span>&nbsp;${value.substring(hypenIndex)}`;
			} else {
				str += `${value.substring(0, hypenIndex - 1)}&nbsp;-&nbsp;<span>${value.substring(hypenIndex + 1)}</span>`;
			}
			highlighterRef.innerHTML = str;
		} else {
			highlighterRef.innerHTML = value;
		}
	}
</script>

<div class="bbDaterange {className}">
	{#if label}
		<Label text={label} {tip} />
	{/if}
	<div id={highlighterId} class="daterange-highlighter form-control {componentClass}" bind:this={highlighterRef}></div>
	<input {id} tabindex="0" class="daterange-input form-control {componentClass} {size}" bind:this={ref} type="daterange" on:mouseup={handleMouseUp} on:keydown={handleKeyDown} />
</div>

<style>
	/* Theming */
	:root {
		--litepicker-is-start-color-bg: var(--bs-blue) !important;
		--litepicker-is-end-color-bg: var(--bs-blue) !important;
		--litepicker-button-apply-color-bg: var(--bs-blue) !important;
		--litepicker-button-cancel-color: var(--text-color) !important;
		--litepicker-button-cancel-color-bg: var(--bg-default) !important;
		--litepicker-is-today-color: var(--litepicker-day-color) !important;
	}
	.daterange-highlighter {
		display: flex;
		justify-content: flex-start;
		align-items: center;
		position: absolute;
		padding: 10px 15px;
		font-size: 14px;
		font-weight: 400;
		line-height: 16px;
	}
	:global(.daterange-highlighter span) {
		background: #0078d7;
		color: white;
	}
	.daterange-input {
		position: relative;
		background-color: transparent !important;
		color: transparent !important;
		user-select: auto !important;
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
