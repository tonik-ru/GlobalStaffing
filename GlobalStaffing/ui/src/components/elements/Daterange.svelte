<!--
    BBA Daterange Picker
    Developer: Kawsar Ahmed
    Example of use:
        <Daterange isRange={true/false} maxYear={12} label="From Date" />
-->
<script lang="ts">
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { onMount } from 'svelte';
	import { Label, Input } from '../../services/elements';
	import { device } from '../../services/utilities/general';

	export let isRange: boolean = true;
	export let label: string = '';
	export let className: string = '';
	export let componentClass: string = '';
	export let startDate = null;
	export let endDate = null;
	export let maxYear: number = 0;
	export let size: string = 'lg'; //lg

	let ref = null;
	let _startDate = null;
	let _endDate = null;
	let _today = new Date();
	let currentYear = _today.getFullYear();

	let _maxYear = currentYear + maxYear,
		_minYear = currentYear - 100;

	if (_maxYear < currentYear) {
		_startDate = _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear;
	}
	let _ranges: object = {
		singleMode: false,
		numberOfMonths: 2,
		numberOfColumns: 2,
		resetButton: true,
	};

	onMount(() => {
		if (ref) {
			let range = 'ranges';
			if (!isRange) {
				_ranges = {};
			}
			// removing left side ranges for mobile
			if ($device.mobile || !isRange) range = '';

			_startDate = startDate;
			_endDate = endDate;
			debugger;

			const picker = new Litepicker({
				element: document.getElementById('litepicker'),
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
				setup: (picker) => {
					picker.on('selected', (date1, date2) => {
						startDate = date1;
						endDate = date2;
					});
				},
				..._ranges,
			});
		}
	});

	$: {
		if (startDate) {
			if (typeof startDate == 'object' && startDate.dateInstance) {
				startDate = startDate.dateInstance;
			}
			startDate = new Date(startDate).toLocaleDateString('us-en');
		}
		if (endDate) {
			if (typeof endDate == 'object' && endDate.dateInstance) {
				endDate = endDate.dateInstance;
			}
			endDate = new Date(endDate).toLocaleDateString('us-en');
		}
	}
</script>

<div class="bbDaterange {className}">
	{#if label}
		<Label text={label} />
	{/if}
	<!-- <Input bind:this={ref} type="daterange" id="litepicker" {...$$restProps} /> -->
	<input class="form-control {componentClass} {size}" bind:this={ref} type="daterange" id="litepicker" {...$$restProps} />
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
	:global(.litepicker) {
		font-family: inherit;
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
