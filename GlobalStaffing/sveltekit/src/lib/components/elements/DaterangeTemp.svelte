<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { Label } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	enum LitePickerType {
		start = 'start',
		end = 'end'
	};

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
		litePickerClass = `litepicker-${randomN}`,
		litePickerType = LitePickerType.start,
		selectedMonthIndex = 0,
		showed = false;

	const firstDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth() - 1, 1),
		lastDayPrevMonth = new Date(_today.getFullYear(), _today.getMonth(), 0),
		firstDayThisMonth = new Date().setDate(1),
		lastDayThisMonth = new Date().setMonth(_today.getMonth() + 1, 0),
		firstDayThisYear = new Date().setMonth(0, 1),
		firstDayLastYear = new Date().setMonth(-12, 1);

	let presets: any = {
		today: [_today, _today],
		yesterday: [new Date(new Date().setDate(_today.getDate() - 1)), new Date(new Date().setDate(_today.getDate() - 1))],
		'last 7 days': [new Date(new Date().setDate(_today.getDate() - 6)), _today],
		'last 30 days': [new Date(new Date().setDate(_today.getDate() - 29)), _today],
		'this month': [new Date(firstDayThisMonth), new Date(lastDayThisMonth)],
		'last month': [new Date(firstDayPrevMonth), new Date(lastDayPrevMonth)],
		'this year': [new Date(firstDayThisYear), _today],
		'last year': [new Date(firstDayLastYear), new Date(new Date(firstDayThisYear).setDate(0))]
	};

	if (typeof preset == 'string') preset = preset.toLowerCase();

	const addLitePickerClass = () => {
		const style = document.createElement('style');
		style.setAttribute('id', litePickerClass);
		style.innerHTML = `.${litePickerClass} { left: ${startPickerRef.getBoundingClientRect().left}px !important; }`;
		document.getElementsByTagName('head')[0].appendChild(style);
	}

	const removeLitePickerClass = () => {
		document.getElementById(litePickerClass)?.remove();
	}

	const addInputsCallbacks = () => {
		document.addEventListener('keyup', function(e: KeyboardEvent) {
			if (e.key === 'Tab') {
				if ((e.target as HTMLInputElement).id === startPickerId) {
					litePickerType = LitePickerType.start;
					startPickerRef.click();
				} else if ((e.target as HTMLInputElement).id === endPickerId) {
					litePickerType = LitePickerType.end;
					litePicker.hide();
					endPickerRef.click();					
				}
			}
		});

		document.addEventListener('click', function(e: MouseEvent) {
			const target = e.target as HTMLButtonElement;
			const innerHTML = target.innerHTML.toLowerCase();

			if (target.parentElement?.className === "container__predefined-ranges") {
				if (innerHTML === 'today') {
					setStartEndDates(presets['today'][0], presets['today'][1]);
				} else if (innerHTML === 'yesterday') {
					setStartEndDates(presets['yesterday'][0], presets['yesterday'][1]);
				} else if (innerHTML === 'last 7 days') {
					setStartEndDates(presets['last 7 days'][0], presets['last 7 days'][1]);
				} else if (innerHTML === 'last 30 days') {
					setStartEndDates(presets['last 30 days'][0], presets['last 30 days'][1]);
				} else if (innerHTML === 'this month') {
					setStartEndDates(presets['this month'][0], presets['this month'][1]);
				} else if (innerHTML === 'last month') {
					setStartEndDates(presets['last month'][0], presets['last month'][1]);
				} else if (innerHTML === 'this year') {
					selectedMonthIndex = 2;
					setStartEndDates(presets['this year'][0], presets['this year'][1]);
				} else if (innerHTML === 'last year') {
					selectedMonthIndex = 3;
					setStartEndDates(presets['last year'][0], presets['last year'][1]);
				}
			}
		});

		startPickerRef.addEventListener('keydown', function(e) {
			e.preventDefault();
			return false;
		});

		endPickerRef.addEventListener('keydown', function(e) {
			e.preventDefault();
			return false;
		});

		startPickerRef.addEventListener('focus', function(e) {
			litePickerType = LitePickerType.start;
			litePicker.hide();
			startPickerRef.click();
		});

		endPickerRef.addEventListener('focus', function(e) {
			litePickerType = LitePickerType.end;
			litePicker.hide();
			endPickerRef.click();
		});

		startPickerRef.addEventListener('click', function(e) {
			litePickerType = LitePickerType.start;
		});

		endPickerRef.addEventListener('click', function(e) {
			litePickerType = LitePickerType.end;
		});
	}

	const handleCells = (immediate = false) => {
		const startTime = new Date(typeof startDate === 'object' ? startDate.dateInstance : startDate).setHours(0, 0, 0, 0);
		const endTime = new Date(typeof endDate === 'object' ? endDate.dateInstance : endDate).setHours(0, 0, 0, 0);

		const cells = document.getElementsByClassName('day-item');

		let startCell: HTMLDivElement | null = null, endCell: HTMLDivElement | null = null;

		for (let i = 0; i < cells.length; i++) {
			const cell = cells[i] as HTMLDivElement;

			const dateTime = new Date(Number(cell.getAttribute('data-time')) || 0).setHours(0, 0, 0, 0);

			if (immediate) {
				if (dateTime === startTime) startCell = cell;
				if (dateTime === endTime) endCell = cell;
			} else {
				if (dateTime === startTime || dateTime === endTime) {
					cell.setAttribute('style', 'background-color: blue !important; color: white !important;');
				} else if (startTime < dateTime && dateTime < endTime) {
					cell.setAttribute('style', 'background-color: #bbdefb; border-radius: 0;');
				} else {
					// cell.setAttribute('style', 'background-color: white; color: #333;');
				}
			}
		}

		if (immediate && startCell && endCell && startCell.closest('.month-item') === endCell.closest('.month-item')) {
			selectedMonthIndex = Array.prototype.indexOf.call(startCell.closest('.month-item')?.parentElement?.children, startCell.closest('.month-item'));
		}
	}

	const setStartEndDates = (date1, date2, isChangeNeeded = false) => {
		startDate = date1;
		endDate = date2;

		handleCells(true);

		litePicker.setDateRange(date1, date2);
		litePicker.hide();

		if (!isChangeNeeded) startPickerRef.click();

		endPickerRef.click();
	}

	const changeYearMonthSelect = () => {
		const yearSelect = document.getElementsByClassName('month-item-year')[0] as HTMLSelectElement;
		const monthSelect = document.getElementsByClassName('month-item-name')[0] as HTMLSelectElement;
		
		if (monthSelect.selectedIndex === 0) {
			yearSelect.selectedIndex += 1;
			monthSelect.selectedIndex = 11;
			yearSelect.dispatchEvent(new Event('change'));
		} else {
			monthSelect.selectedIndex -= 1;
		}
		monthSelect.dispatchEvent(new Event('change'));
	}

	const addLitePickerPosition = () => {
		const litepicker = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;
		if (!litepicker.classList.contains(litePickerClass)) litepicker.classList.add(litePickerClass);
	}

	const addInputClass = () => {
		if (litePickerType === LitePickerType.start) {
			if (!startPickerRef.classList.contains('picker-input-outline')) startPickerRef.classList.add('picker-input-outline');
		} else {
			if (!endPickerRef.classList.contains('picker-input-outline')) endPickerRef.classList.add('picker-input-outline');
		}
	}

	const removeInputClass = () => {
		if (startPickerRef.classList.contains('picker-input-outline')) startPickerRef.classList.remove('picker-input-outline');
		if (endPickerRef.classList.contains('picker-input-outline')) endPickerRef.classList.remove('picker-input-outline');
	}

	onMount(() => {
		addLitePickerClass();
		addInputsCallbacks();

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
				picker.on('render', (ui) => {
					if ((selectedMonthIndex === 2 || selectedMonthIndex === 3) && showed) {
						selectedMonthIndex = 0;
						showed = false;
						changeYearMonthSelect();
					} else {
						setTimeout(() => {
							handleCells();
						}, 0);
					}
				});

				picker.on('preselect', (date1, date2) => {
					setStartEndDates(date1, date2, true);
				});

				picker.on('hide', () => {
					removeInputClass();
				});

				picker.on('show', (ui) => {
					addLitePickerPosition();
					addInputClass();

					if (selectedMonthIndex === 1) {
						changeYearMonthSelect();
						selectedMonthIndex = 0;
					}

					if (selectedMonthIndex === 2) {
						showed = true;
						litePicker.gotoDate(presets['this year'][1]);
					}

					if (selectedMonthIndex === 3) {
						showed = true;
						litePicker.gotoDate(presets['last year'][1]);
					}
				});
			}
		});

		if (preset && typeof preset != 'number' && presets[preset]) {
			litePicker.setDateRange(presets[preset][0], presets[preset][1]);

			startDate = presets[preset][0];
			endDate = presets[preset][1];
		}
		if (preset && typeof preset == 'number') {
			litePicker.setDateRange(_today, new Date(new Date().setDate(_today.getDate() + preset)).toLocaleDateString('en-US'));

			startDate = _today;
			endDate = new Date(new Date().setDate(_today.getDate() + preset)).toLocaleDateString('en-US');
		}
	});

	onDestroy(() => {
		removeLitePickerClass();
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

	.picker-input-outline {
		outline: 2px solid var(--bba-primary) !important;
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

	:global(.litepicker .container__days .day-item.is-end-date) {
		background-color: #2196f3 !important;	
	}

	:global(.litepicker .container__days .day-item.is-start-date.is-flipped) {
		background-color: #2196f3 !important;	
	}

	:global(.litepicker .container__days .day-item.is-end-date.is-flipped) {
		background-color: #2196f3 !important;	
	}
</style>