<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { imask } from '@imask/svelte';
	import IMask from 'imask';
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { Label } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { createEventDispatcher } from 'svelte';

	enum LitePickerType {
		start = 'start',
		end = 'end'
	}

	let ref: HTMLDivElement;
	const dispatch = createEventDispatcher();
	const randomN = Math.floor(Math.random() * 10000);
	export let label: string = '',
		tip: string = '',
		required: boolean = false,
		className: string = '',
		componentClass: string = '',
		componentDefaulClasses: string = 'form-control b-0 px-1',
		labelClass: string = '',
		elementClass: string = '',
		bgInputClass: string = 'bg-input',
		borderPill: boolean = false,
		startDate: any,
		endDate: any,
		maxDate: any = '',
		maxYear: number = 0,
		size: string = 'md', // lg, md
		width: number | undefined = undefined,
		preset: 'today' | 'yesterday' | 'last 7 days' | 'last 30 days' | 'this month' | 'last month' | 'this year' | 'last year' | string | number | null = null,
		autoShow: boolean = false,
		onClose: (() => void) | undefined = undefined;

	let pickerContainerRef: HTMLDivElement,
		startPickerRef: HTMLInputElement,
		endPickerRef: HTMLInputElement,
		sPickerRef: HTMLInputElement,
		ePickerRef: HTMLInputElement,
		litePicker: Litepicker,
		hLitePicker: HTMLDivElement,
		startPickerId = 'startpicker-' + randomN,
		endPickerId = 'endpicker-' + randomN,
		_today = new Date(),
		currentYear = _today.getFullYear(),
		_maxYear = currentYear + maxYear,
		_minYear = currentYear - 100,
		sDate,
		eDate,
		sMask,
		eMask,
		litePickerClass = `litepicker-${randomN}`,
		litePickerType = LitePickerType.start,
		selectedMonthIndex = 0,
		showed = false,
		interacted = false,
		startCleared = false,
		endCleared = false;

	const dateFormat = 'MM`/DD`/YYYY';
	const options: any = {
		mask: Date,
		pattern: dateFormat,
		lazy: false,
		max: maxDate ? new Date(maxDate) : undefined,
		format: function (date) {
			return getFormattedString(date);
		},
		parse: function (str) {
			return getFormattedString(str);
		},
		blocks: {
			YYYY: {
				mask: IMask.MaskedRange,
				from: 1970,
				to: 2099
			},
			MM: {
				mask: IMask.MaskedRange,
				from: 1,
				to: 12
			},
			DD: {
				mask: IMask.MaskedRange,
				from: 1,
				to: 31
			}
		}
	};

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

	const removeLitePickerClass = () => {
		document.getElementById(litePickerClass)?.remove();
	};

	let keyupHandler: (e: KeyboardEvent) => void;
	let mouseupHandler: (e: MouseEvent) => void;
	let clickHandler: (e: MouseEvent) => void;
	let sPickerClickHandler: (e: MouseEvent) => void;
	let ePickerClickHandler: (e: MouseEvent) => void;
	let sPickerInputHandler: (e: Event) => void;
	let ePickerInputHandler: (e: Event) => void;

	const addInputsCallbacks = () => {
		keyupHandler = (e: KeyboardEvent) => {
			if (e.key === 'Tab') {
				if ((e.target as HTMLInputElement).id === startPickerId) {
					litePickerType = LitePickerType.start;
					startPickerRef?.click();
				} else if ((e.target as HTMLInputElement).id === endPickerId) {
					litePickerType = LitePickerType.end;
					endPickerRef?.click();
				}
			}
		};

		mouseupHandler = (e: MouseEvent) => {
			const target = e.target as HTMLElement;

			if (startCleared || endCleared) {
				if (!hLitePicker?.contains(target) && sPickerRef != target && ePickerRef != target) {
					if (startCleared) {
						startDate = undefined;
						if (sMask) sMask.value = '';
						startCleared = false;
					}
					if (endCleared) {
						endDate = undefined;
						if (eMask) eMask.value = '';
						endCleared = false;
					}
					if (!startDate && !endDate) {
						litePicker?.clearSelection();
					}
				}
				return;
			}

			if (startDate && endDate) {
				if (!interacted) return false;
				if (!hLitePicker.contains(target) && sPickerRef != target && ePickerRef != target) setSEDates(true);
			}
		};

		clickHandler = (e: MouseEvent) => {
			const target = e.target as HTMLElement;
			const innerHTML = target.innerHTML.toLowerCase();

			if (target.parentElement?.className === 'container__predefined-ranges') {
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

			if (litePicker && hLitePicker && !hLitePicker.classList.contains('is-hidden')) {
				const isInsidePicker =
					hLitePicker.contains(target) ||
					target === sPickerRef ||
					target === ePickerRef ||
					target === startPickerRef ||
					target === endPickerRef ||
					target === pickerContainerRef ||
					target === ref ||
					ref?.contains(target) ||
					!!target.classList.contains('day-item') ||
					!!target.classList.contains('container__main') ||
					!!target?.closest('div[class*="container__"]') ||
					!!target.closest('.litepicker');

				const isOutsideClick = !isInsidePicker;

				console.log(isOutsideClick, target, target?.closest('div[class*="container__"]'));
				if (isOutsideClick) {
					litePicker.emit('button:apply');
				}
			}
		};

		sPickerClickHandler = (e: MouseEvent) => {
			if (!startDate && !endDate) {
				setStartEndDates(presets['last 7 days'][0], presets['last 7 days'][1]);
			}
			litePickerType = LitePickerType.start;
			startPickerRef?.click();
		};

		ePickerClickHandler = (e: MouseEvent) => {
			if (!startDate && !endDate) {
				setStartEndDates(presets['last 7 days'][0], presets['last 7 days'][1]);
			}
			litePickerType = LitePickerType.end;
			endPickerRef?.click();
		};

		sPickerInputHandler = (e: Event) => {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			startCleared = value === '';
		};

		ePickerInputHandler = (e: Event) => {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			endCleared = value === '';
		};

		document.addEventListener('keyup', keyupHandler);
		document.addEventListener('mouseup', mouseupHandler);
		document.addEventListener('click', clickHandler);
		sPickerRef.addEventListener('click', sPickerClickHandler);
		ePickerRef.addEventListener('click', ePickerClickHandler);
		sPickerRef.addEventListener('input', sPickerInputHandler);
		ePickerRef.addEventListener('input', ePickerInputHandler);
	};

	const removeInputsCallbacks = () => {
		if (keyupHandler) document.removeEventListener('keyup', keyupHandler);
		if (mouseupHandler) document.removeEventListener('mouseup', mouseupHandler);
		if (clickHandler) document.removeEventListener('click', clickHandler);
		if (sPickerClickHandler && sPickerRef) sPickerRef.removeEventListener('click', sPickerClickHandler);
		if (ePickerClickHandler && ePickerRef) ePickerRef.removeEventListener('click', ePickerClickHandler);
		if (sPickerInputHandler && sPickerRef) sPickerRef.removeEventListener('input', sPickerInputHandler);
		if (ePickerInputHandler && ePickerRef) ePickerRef.removeEventListener('input', ePickerInputHandler);
	};

	const handleCells = (immediate = false) => {
		let startTime = startDate ? new Date(startDate.dateInstance ? startDate.dateInstance : startDate).setHours(0, 0, 0, 0) : undefined;
		let endTime = endDate ? new Date(endDate.dateInstance ? endDate.dateInstance : endDate).setHours(0, 0, 0, 0) : undefined;

		if (!endTime || !startTime) return false;

		const cells = document.getElementsByClassName('day-item');

		let startCell: HTMLDivElement | null = null,
			endCell: HTMLDivElement | null = null;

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
					cell.setAttribute('style', ' border-radius: 0;');
				} else {
					// cell.setAttribute('style', 'background-color: white; color: #333;');
				}
			}
		}

		if (immediate && startCell && endCell && startCell.closest('.month-item') === endCell.closest('.month-item')) {
			selectedMonthIndex = Array.prototype.indexOf.call(startCell.closest('.month-item')?.parentElement?.children, startCell.closest('.month-item'));
		}

		return true;
	};

	const setStartEndDates = (date1, date2, isChangeNeeded = false) => {
		startDate = date1;
		endDate = date2;
		startCleared = false;
		endCleared = false;
		let handled = handleCells(true);

		if (startDate && endDate) {
			litePicker.setDateRange(date1, date2);
			// litePicker.hide();
		}

		if (!isChangeNeeded) {
			if (sPickerRef) {
				sPickerRef.click();
			}
		} else {
			if (ePickerRef) {
				ePickerRef.click();
			}
		}
	};

	let error = false;
	const setSEDates = (hide = false) => {
		if (hide && new Date(startDate).getTime() > new Date(endDate).getTime()) {
			[startDate, endDate] = [endDate, startDate];
		}
		if (sMask) sMask.value = String(startDate ?? '');
		if (eMask) eMask.value = String(endDate ?? '');

		interacted = true;
		removeError();
	};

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
	};

	let positionRetries = 0;
	const MAX_POSITION_RETRIES = 10;

	const addLitePickerPosition = () => {
		const element = pickerContainerRef;
		if (!element) {
			if (positionRetries < MAX_POSITION_RETRIES) {
				positionRetries++;
				setTimeout(() => addLitePickerPosition(), 50);
			}
			return;
		}

		const rect = element.getBoundingClientRect();

		if (!rect || rect.width === 0 || (rect.left === 0 && rect.top === 0 && rect.width === 0 && rect.height === 0)) {
			if (positionRetries < MAX_POSITION_RETRIES) {
				positionRetries++;
				setTimeout(() => addLitePickerPosition(), 50);
			}
			return;
		}

		positionRetries = 0;

		const viewportWidth = window.innerWidth;
		const viewportHeight = window.innerHeight;
		const pickerWidth = 720;
		const pickerHeight = 400;

		let left = rect.left;
		let top = rect.bottom + 2;

		if (left + pickerWidth > viewportWidth) {
			left = viewportWidth - pickerWidth - 20;
		}
		if (left < 20) {
			left = 20;
		}

		if (top + pickerHeight > viewportHeight) {
			top = rect.top - pickerHeight - 2;
		}
		if (top < 20) {
			top = 20;
		}

		const existingStyle = document.getElementById(litePickerClass);
		if (existingStyle) {
			existingStyle.innerHTML = `.${litePickerClass} { left: ${left}px !important; top: ${top}px !important; }`;
		} else {
			const style = document.createElement('style');
			style.setAttribute('id', litePickerClass);
			style.innerHTML = `.${litePickerClass} { left: ${left}px !important; top: ${top}px !important; }`;
			document.getElementsByTagName('head')[0].appendChild(style);
		}
	};
	let inlineStartInput: HTMLInputElement | null = null;
	let inlineEndInput: HTMLInputElement | null = null;
	const addInputClass = () => {
		if (litePickerType === LitePickerType.start) {
			if (sPickerRef && !sPickerRef.classList.contains('picker-input-outline')) sPickerRef.classList.add('picker-input-outline');
		} else {
			if (ePickerRef && !ePickerRef.classList.contains('picker-input-outline')) ePickerRef.classList.add('picker-input-outline');
		}
	};
	const removeInputClass = () => {
		if (sPickerRef && sPickerRef.classList.contains('picker-input-outline')) sPickerRef.classList.remove('picker-input-outline');
		if (ePickerRef && ePickerRef.classList.contains('picker-input-outline')) ePickerRef.classList.remove('picker-input-outline');
	};
	const addMasks = () => {
		sMask = IMask(sPickerRef, options).on('complete', sComplete);
		eMask = IMask(ePickerRef, options).on('complete', eComplete);
	};

	const removeMasks = () => {
		if (sMask) {
			sMask.off('complete', sComplete);
			sMask.destroy();
		}
		if (eMask) {
			eMask.off('complete', eComplete);
			eMask.destroy();
		}
	};
	const getFormattedString = (d) => {
		let retString = '';

		const date = new Date(d);

		if (date.getMonth() < 9) {
			retString += '0' + (date.getMonth() + 1);
		} else {
			retString += date.getMonth() + 1;
		}

		retString += '/';

		if (date.getDate() < 10) {
			retString += '0' + date.getDate();
		} else {
			retString += date.getDate();
		}

		retString += '/' + date.getFullYear();
		return retString;
	};

	function sComplete(el) {
		if (el && el.target && el.target.value) {
			setTimeout(() => {
				if (!isNaN(Date.parse(el.target.value))) setStartEndDates(el.target.value, endDate, true);
			}, 500);
		}
	}

	function eComplete(el) {
		if (el && el.target && el.target.value) {
			setTimeout(() => {
				if (!isNaN(Date.parse(el.target.value))) setStartEndDates(startDate, el.target.value, true);
			}, 500);
		}
	}

	let scrollListener: () => void;
	let resizeListener: () => void;

	onMount(async () => {
		addInputsCallbacks();
		addMasks();

		scrollListener = () => {
			const litepickerEl = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;
			if (litePicker && litepickerEl && !litepickerEl.classList.contains('is-hidden')) {
				addLitePickerPosition();
			}
		};

		resizeListener = () => {
			const litepickerEl = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;
			if (litePicker && litepickerEl && !litepickerEl.classList.contains('is-hidden')) {
				addLitePickerPosition();
			}
		};

		window.addEventListener('scroll', scrollListener, true);
		window.addEventListener('resize', resizeListener);

		const ranges = $device.mobile ? '' : 'ranges';
		litePicker = new Litepicker({
			element: startPickerRef,
			elementEnd: endPickerRef,
			format: 'MM/DD/YYYY',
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
					'Last Year': presets['last year']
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
				picker.on('hide', (event) => {
					console.log(event);
					removeInputClass();
				});
				picker.on('button:apply', () => {
					dispatch('close');
					// if (onClose && startDate && endDate) {
					// 	setTimeout(() => {

					// 		onClose();
					// 	}, 0);
					// }
				});

				picker.on('preselect', (date1, date2) => {
					const newStart = date1 ?? startDate;
					const newEnd = date2 ?? endDate;
					setStartEndDates(newStart, newEnd, true);
				});

				picker.on('show', (ui) => {
					positionRetries = 0;
					requestAnimationFrame(() => {
						addLitePickerPosition();
						setTimeout(() => {
							addInputClass();
							addLitePickerPosition();
						}, 0);
					});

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

		setTimeout(() => {
			hLitePicker = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;
		}, 0);

		if (preset && typeof preset != 'number' && presets[preset]) {
			litePicker.setDateRange(presets[preset][0], presets[preset][1]);

			startDate = getFormattedString(presets[preset][0]);
			endDate = getFormattedString(presets[preset][1]);
		}

		if (preset && typeof preset == 'number') {
			litePicker.setDateRange(_today, new Date(new Date().setDate(_today.getDate() + preset)));

			startDate = getFormattedString(_today);
			endDate = getFormattedString(new Date().setDate(_today.getDate() + preset));
		}

		if (autoShow) {
			positionRetries = 0;
			requestAnimationFrame(() => {
				requestAnimationFrame(() => {
					setTimeout(() => {
						if (litePicker) {
							litePicker.show();
							setStartEndDates(presets['last 7 days'][0], presets['last 7 days'][1]);
						}
					}, 50);
				});
			});
		}
	});

	const handleClickOutside = (event: MouseEvent) => {
		const target = event.target as HTMLElement;
		if (target === startPickerRef || target === endPickerRef || target === sPickerRef || target === ePickerRef || target === pickerContainerRef || target === ref) {
			event.preventDefault();
			event.stopPropagation();
			return;
		}
		litePicker.hide();
	};

	onDestroy(() => {
		const picker = litePicker ? litePicker['ui'] : null;
		removeLitePickerClass();
		removeInputsCallbacks();
		removeMasks();
		litePicker?.destroy();
		if (picker) {
			picker.remove();
		}
		if (scrollListener) {
			window.removeEventListener('scroll', scrollListener, true);
		}
		if (resizeListener) {
			window.removeEventListener('resize', resizeListener);
		}
	});

	$: {
		if (startDate) {
			if (startDate.dateInstance) {
				startDate = startDate.dateInstance;
			}
			startDate = getFormattedString(startDate);
		}
		if (endDate) {
			if (endDate.dateInstance) {
				endDate = endDate.dateInstance;
			}
			endDate = getFormattedString(endDate);
		}
		if (startDate && endDate) {
			removeError();
		}
	}

	$: {
		if (startDate || endDate) setSEDates();
		if (startDate && endDate) {
			removeError();
		}
	}

	const removeError = () => {
		error = false;
		if (ref) {
			ref.classList.remove('error');
		}
	};
</script>

<div
	bind:this={ref}
	tabindex="0"
	role="button"
	class="bbDaterange flex flex-col {className} {error ? 'error' : ''}"
	style="width: {width ? width + 'px' : 'auto'};"
	data-required={required}
	data-filled={startDate && endDate ? 'true' : 'false'}
>
	{#if label}
		<Label text={label} {tip} className={labelClass} />
	{/if}

	<div
		class="b-1 b-r {bgInputClass} flex flex-row items-center justify-center gap-1 {elementClass}"
		class:br-100={borderPill}
		bind:this={pickerContainerRef}
		on:click={() => (interacted = true)}
		on:keyup={(e) => e.key === 'Enter' && (interacted = true)}
		role="button"
		tabindex="0"
	>
		<input
			tabindex="0"
			id={startPickerId}
			class="daterange-input {componentDefaulClasses} {componentClass} {size}"
			bind:this={sPickerRef}
			bind:value={sDate}
			style={borderPill ? 'border-top-left-radius: 100px; border-bottom-left-radius: 100px;' : ''}
		/>
		<input class="litepicker-input" bind:this={startPickerRef} bind:value={startDate} on:input={() => (interacted = true)} />
		<span class={bgInputClass}>-</span>
		<input
			tabindex="0"
			id={endPickerId}
			class="daterange-input {componentDefaulClasses} {componentClass} {size}"
			bind:this={ePickerRef}
			bind:value={eDate}
			style={borderPill ? 'border-top-right-radius: 100px; border-bottom-right-radius: 100px;' : ''}
		/>
		<input class="litepicker-input" bind:this={endPickerRef} bind:value={endDate} on:input={() => (interacted = true)} />
	</div>
</div>

<style>
	.bbDaterange {
		position: relative;
	}
	.bbDaterange.error > div {
		border-color: var(--bs-danger) !important;
		outline-color: var(--bs-danger) !important;
		outline-width: 2px !important;
		outline-offset: 2px !important;
		outline-style: solid !important;
		border-radius: var(--border-radius) !important;
		transition: none !important;
	}

	input {
		text-align: center;
	}

	.litepicker-input {
		visibility: hidden;
		position: absolute;
		z-index: -10;
	}
	.daterange-input:focus {
		outline: 2px solid var(--bba-primary) !important;
		outline-offset: -2px !important;
	}

	.picker-input-outline {
		outline: 2px solid var(--bba-primary) !important;
	}

	:global(.litepicker) {
		font-family: inherit;
	}

	:global(.litepicker .container__main) {
		box-shadow: 0px 2px 19px 0px rgb(10 11 15 / 3%) !important;
		position: relative !important;
		z-index: 2 !important;
	}
	:global(html[data-theme='dark'] .litepicker .container__main) {
		box-shadow: 0px 2px 19px 0px rgb(10 11 15 / 51%) !important;
		position: relative !important;
		z-index: 2 !important;
	}

	:global(.litepicker .container__footer) {
		background: var(--bg-whitesmoke) !important;
		/* border-top: 2px solid var(--bg-default) !important; */
		border-top-right-radius: 0 !important;
		border-top-left-radius: 0 !important;
		margin: 0 !important;
		box-shadow: var(--shadow-ss) !important;
	}
	:global(.litepicker .container__months) {
		border-top-left-radius: 0 !important;
		border-bottom-left-radius: 0 !important;
		border-bottom-right-radius: 0 !important;
	}
	:global(.litepicker .container__footer .button-cancel) {
		display: none !important;
	}
	:global(.litepicker .container__footer .button-apply) {
		font-weight: 600 !important;
		background: var(--bg-primary) !important;
		padding: 8px 16px !important;
		border-radius: var(--border-radius) !important;
		line-height: 1.5 !important;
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
		background-color: var(--bg-default);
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

	:global(.litepicker .container__days .day-item.is-end-date),
	:global(.litepicker .container__days .day-item.is-start-date.is-flipped),
	:global(.litepicker .container__days .day-item.is-end-date.is-flipped) {
		background-color: #2196f3 !important;
	}

	:global(.litepicker .daterange-inputs-inline) {
		display: flex;
		justify-content: center;
		border-bottom: 1px solid #e5e7eb;
	}

	:global(html[data-theme='dark'] .litepicker .daterange-inputs-inline) {
		border-bottom-color: #374151;
	}

	:global(.litepicker .daterange-inputs-inline input) {
		font-size: 13px;
	}

	:global(.litepicker .daterange-inputs-inline .daterange-input-inline) {
		border: none !important;
		outline: none !important;
		border-radius: 3px !important;
	}

	:global(.litepicker .daterange-inputs-inline .daterange-input-inline:focus) {
		outline: 2px solid var(--bba-primary) !important;
		outline-offset: -2px !important;
	}
</style>
