<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { imask } from '@imask/svelte';
	import IMask from 'imask';
	import Litepicker from 'litepicker';
	import 'litepicker/dist/plugins/ranges';
	import 'litepicker/dist/plugins/mobilefriendly';
	import { Label } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';

	enum LitePickerType {
		start = 'start',
		end = 'end'
	}

	let ref: HTMLDivElement;
	const randomN = Math.floor(Math.random() * 10000);
	export let label: string = '',
		tip: string = '',
		required: boolean = false,
		className: string = '',
		componentClass: string = '',
		labelClass: string = '',
		startDate: any,
		endDate: any,
		maxDate: any = '',
		maxYear: number = 0,
		size: string = 'md', // lg, md
		width: number | undefined = undefined,
		preset: 'today' | 'yesterday' | 'last 7 days' | 'last 30 days' | 'this month' | 'last month' | 'this year' | 'last year' | string | number | null = null,
		hideInputs: boolean = false,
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
		endCleared = false,
		pendingClose = false,
		lastCommittedRangeKey = '',
		removeDocCallbacks: (() => void) | undefined = undefined,
		autoShowTimer: ReturnType<typeof setTimeout> | undefined = undefined,
		destroyed = false,
		isInitialMount = true,
		initialMountTimer: ReturnType<typeof setTimeout> | undefined = undefined,
		pickerIsOpen = false;

	type AnyDateLike = Date | string | number | { dateInstance: Date } | null | undefined;

	const pad2 = (n: number) => String(n).padStart(2, '0');

	const parseMMDDYYYY = (value: string): Date | undefined => {
		const m = value.trim().match(/^(\d{1,2})\/(\d{1,2})\/(\d{4})$/);
		if (!m) return undefined;
		const mm = Number(m[1]);
		const dd = Number(m[2]);
		const yyyy = Number(m[3]);
		if (!mm || !dd || !yyyy) return undefined;
		const d = new Date(yyyy, mm - 1, dd);
		if (d.getFullYear() !== yyyy || d.getMonth() !== mm - 1 || d.getDate() !== dd) return undefined;
		return d;
	};

	const toDate = (v: AnyDateLike): Date | undefined => {
		if (!v) return undefined;
		if (v instanceof Date) return new Date(v.getTime());
		if (typeof v === 'number') {
			const d = new Date(v);
			return isNaN(d.getTime()) ? undefined : d;
		}
		if (typeof v === 'string') {
			const parsed = parseMMDDYYYY(v);
			if (parsed) return parsed;
			const d = new Date(v);
			return isNaN(d.getTime()) ? undefined : d;
		}
		if (typeof v === 'object' && 'dateInstance' in v && v.dateInstance instanceof Date) return new Date(v.dateInstance.getTime());
		return undefined;
	};

	const formatMMDDYYYY = (v: AnyDateLike): string | undefined => {
		const d = toDate(v);
		if (!d) return undefined;
		return `${pad2(d.getMonth() + 1)}/${pad2(d.getDate())}/${d.getFullYear()}`;
	};

	const requestClose = () => {
		if (!onClose || pendingClose || isInitialMount) return;
		pendingClose = true;
		setTimeout(() => {
			pendingClose = false;
			onClose?.();
		}, 0);
	};

	const syncMasks = () => {
		if (sMask) sMask.value = String(startDate ?? '');
		if (eMask) eMask.value = String(endDate ?? '');
	};

	const commitRange = (start: AnyDateLike, end: AnyDateLike, opts?: { syncPicker?: boolean; hidePicker?: boolean; triggerClose?: boolean }) => {
		const s = toDate(start);
		const e = toDate(end);
		if (!s || !e) return;

		const [startD, endD] = s.getTime() <= e.getTime() ? [s, e] : [e, s];
		startDate = formatMMDDYYYY(startD);
		endDate = formatMMDDYYYY(endD);
		startCleared = false;
		endCleared = false;
		interacted = true;
		removeError();
		syncMasks();

		const key = `${startDate ?? ''}|${endDate ?? ''}`;
		lastCommittedRangeKey = key;

		if (opts?.syncPicker !== false && litePicker) {
			litePicker.setDateRange(startD, endD);
			if (typeof litePicker.gotoDate === 'function') litePicker.gotoDate(startD);
			setTimeout(() => handleCells(), 0);
		}

		if (opts?.hidePicker && litePicker && !hideInputs) litePicker.hide();
		if (opts?.triggerClose) requestClose();
	};

	const dateFormat = 'MM`/DD`/YYYY';
	const options: any = {
		mask: Date,
		pattern: dateFormat,
		lazy: false,
		max: maxDate ? new Date(maxDate) : undefined,
		format: function (date) {
			return formatMMDDYYYY(date) ?? '';
		},
		parse: function (str) {
			return toDate(str) ?? new Date('');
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

	const addLitePickerClass = () => {
		if (!pickerContainerRef) return;

		const rect = pickerContainerRef.getBoundingClientRect();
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

	const removeLitePickerClass = () => {
		document.getElementById(litePickerClass)?.remove();
	};

	const moveInputsToLitepicker = () => {
		if (!hideInputs || !hLitePicker || !sPickerRef || !ePickerRef) return;

		const container = hLitePicker.querySelector('.container__main');
		if (!container || container.querySelector('.litepicker-inline-inputs')) return;

		const inputWrapper = document.createElement('div');
		inputWrapper.className = 'litepicker-inline-inputs';
		inputWrapper.style.cssText = 'display: flex; gap: 8px; align-items: center; padding: 12px 16px; background: var(--bg-default);';

		const inputContainer = document.createElement('div');
		inputContainer.style.cssText =
			'display: flex; flex-row; align-items: center; justify-content: center; gap: 4px; border: 1px solid var(--bs-border-color); border-radius: var(--border-radius); background: var(--bg-input); padding: 4px 8px;';

		const startInputClone = sPickerRef.cloneNode(true) as HTMLInputElement;
		const separator = document.createElement('span');
		separator.textContent = '-';
		separator.style.cssText = 'background: var(--bg-input);';
		const endInputClone = ePickerRef.cloneNode(true) as HTMLInputElement;

		inputContainer.appendChild(startInputClone);
		inputContainer.appendChild(separator);
		inputContainer.appendChild(endInputClone);
		inputWrapper.appendChild(inputContainer);

		container.insertBefore(inputWrapper, container.firstChild);

		sPickerRef = startInputClone;
		ePickerRef = endInputClone;
		addMasks();

		sPickerRef.addEventListener('click', function () {
			litePickerType = LitePickerType.start;
		});

		ePickerRef.addEventListener('click', function () {
			litePickerType = LitePickerType.end;
		});

		sPickerRef.addEventListener('input', function (e) {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			startCleared = value === '';
		});

		ePickerRef.addEventListener('input', function (e) {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			endCleared = value === '';
		});
	};

	const addInputsCallbacks = () => {
		const onKeyUp = (e: KeyboardEvent) => {
			if (e.key === 'Tab') {
				if ((e.target as HTMLInputElement).id === startPickerId) {
					litePickerType = LitePickerType.start;
					startPickerRef?.click();
				} else if ((e.target as HTMLInputElement).id === endPickerId) {
					litePickerType = LitePickerType.end;
					litePicker.hide();
					endPickerRef?.click();
				}
			}
		};

		const onMouseUp = (e: MouseEvent) => {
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

			if (startDate && endDate && interacted) {
				if (!hLitePicker?.contains(target) && sPickerRef != target && ePickerRef != target) {
					const s = toDate(startDate);
					const e2 = toDate(endDate);
					if (s && e2) commitRange(s, e2, { syncPicker: true });
				}
			}
		};

		const onDocClick = (e: MouseEvent) => {
			const target = e.target as HTMLElement;
			const rangesContainer = target.closest('.container__predefined-ranges');
			if (!rangesContainer) return;

			const button = target.closest('button');
			const text = (button?.textContent ?? '').trim().toLowerCase();
			if (!text) return;

			if (text === 'today') commitRange(presets['today'][0], presets['today'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'yesterday') commitRange(presets['yesterday'][0], presets['yesterday'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'last 7 days') commitRange(presets['last 7 days'][0], presets['last 7 days'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'last 30 days') commitRange(presets['last 30 days'][0], presets['last 30 days'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'this month') commitRange(presets['this month'][0], presets['this month'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'last month') commitRange(presets['last month'][0], presets['last month'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			else if (text === 'this year') {
				selectedMonthIndex = 2;
				commitRange(presets['this year'][0], presets['this year'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			} else if (text === 'last year') {
				selectedMonthIndex = 3;
				commitRange(presets['last year'][0], presets['last year'][1], { syncPicker: true, hidePicker: !hideInputs, triggerClose: hideInputs });
			}
		};

		sPickerRef.addEventListener('click', function (e) {
			if (!startDate && !endDate) {
				commitRange(presets['last 7 days'][0], presets['last 7 days'][1], { syncPicker: true });
			}
			litePickerType = LitePickerType.start;
			litePicker?.hide();
			startPickerRef?.click();
		});

		ePickerRef.addEventListener('click', function (e) {
			if (!startDate && !endDate) {
				commitRange(presets['last 7 days'][0], presets['last 7 days'][1], { syncPicker: true });
			}
			litePickerType = LitePickerType.end;
			litePicker?.hide();
			endPickerRef?.click();
		});

		sPickerRef.addEventListener('input', function (e) {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			startCleared = value === '';
		});

		ePickerRef.addEventListener('input', function (e) {
			const value = (e.target as HTMLInputElement).value.replace(/[_\/]/g, '').trim();
			endCleared = value === '';
		});

		document.addEventListener('keyup', onKeyUp);
		document.addEventListener('mouseup', onMouseUp);
		document.addEventListener('click', onDocClick);

		return () => {
			document.removeEventListener('keyup', onKeyUp);
			document.removeEventListener('mouseup', onMouseUp);
			document.removeEventListener('click', onDocClick);
		};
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

	let error = false;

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

	const addLitePickerPosition = () => {
		const litepicker = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;
		if (litepicker && !litepicker.classList.contains(litePickerClass)) litepicker.classList.add(litePickerClass);
	};

	const addTodayButtons = () => {
		const monthHeaders = document.querySelectorAll('.litepicker .month-item-header');
		if (!monthHeaders || monthHeaders.length === 0) return;

		monthHeaders.forEach((header) => {
			if (header.querySelector('.today-btn')) return;

			const todayBtn = document.createElement('button');
			todayBtn.className = 'today-btn';
			todayBtn.type = 'button';
			todayBtn.textContent = 'Today';
			todayBtn.style.cssText = 'margin-left: 4px; padding: 1px 6px; font-size: 10px; font-weight: 500; border-radius: 3px; cursor: pointer; white-space: nowrap;';

			todayBtn.addEventListener('click', (e) => {
				e.preventDefault();
				e.stopPropagation();
				const today = new Date();

				if (litePicker && typeof litePicker.gotoDate === 'function') {
					litePicker.gotoDate(today);
				}

				setTimeout(() => {
					if (litePickerType === LitePickerType.start) {
						startDate = formatMMDDYYYY(today);
					} else {
						endDate = formatMMDDYYYY(today);
					}
					if (litePicker && startDate && endDate) {
						const s = toDate(startDate);
						const e = toDate(endDate);
						if (s && e) litePicker.setDateRange(s, e);
					}
					syncMasks();
				}, 100);
			});

			header.appendChild(todayBtn);
		});
	};

	const addInputClass = () => {
		if (hideInputs) return;
		if (litePickerType === LitePickerType.start) {
			if (sPickerRef && !sPickerRef.classList.contains('picker-input-outline')) sPickerRef.classList.add('picker-input-outline');
		} else {
			if (ePickerRef && !ePickerRef.classList.contains('picker-input-outline')) ePickerRef.classList.add('picker-input-outline');
		}
	};

	const removeInputClass = () => {
		if (hideInputs) return;
		if (sPickerRef && sPickerRef.classList.contains('picker-input-outline')) sPickerRef.classList.remove('picker-input-outline');
		if (ePickerRef && ePickerRef.classList.contains('picker-input-outline')) ePickerRef.classList.remove('picker-input-outline');
	};

	const addMasks = () => {
		sMask = IMask(sPickerRef, options).on('complete', sComplete);
		eMask = IMask(ePickerRef, options).on('complete', eComplete);
	};

	function sComplete(el) {
		if (el && el.target && el.target.value) {
			setTimeout(() => {
				const s = toDate(el.target.value);
				const e = toDate(endDate);
				if (s && e) commitRange(s, e, { syncPicker: true, hidePicker: true });
			}, 500);
		}
	}

	function eComplete(el) {
		if (el && el.target && el.target.value) {
			setTimeout(() => {
				const s = toDate(startDate);
				const e = toDate(el.target.value);
				if (s && e) commitRange(s, e, { syncPicker: true, hidePicker: true });
			}, 500);
		}
	}

	onMount(async () => {
		removeDocCallbacks = addInputsCallbacks();
		if (!hideInputs) {
			addMasks();
		}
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
					addLitePickerClass();
					addTodayButtons();
				});

				picker.on('hide', () => {
					removeInputClass();
					pickerIsOpen = false;
				});

				picker.on('preselect', (date1, date2) => {
					if (!date1 || !date2) return;
					commitRange(date1, date2, { syncPicker: false });
				});

				picker.on('selected', (date1, date2) => {
					if (!date1 || !date2) return;
					commitRange(date1, date2, { syncPicker: false, hidePicker: !hideInputs, triggerClose: hideInputs });
				});

				picker.on('show', (ui) => {
					pickerIsOpen = true;

					setTimeout(() => {
						addLitePickerPosition();
						addInputClass();
						addLitePickerClass();
						addTodayButtons();
					}, 50);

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
		hLitePicker = document.getElementsByClassName('litepicker')[0] as HTMLDivElement;

		moveInputsToLitepicker();

		if (preset && typeof preset != 'number' && presets[preset]) {
			commitRange(presets[preset][0], presets[preset][1], { syncPicker: true });
		}

		if (preset && typeof preset == 'number') {
			commitRange(_today, new Date(new Date().setDate(_today.getDate() + preset)), { syncPicker: true });
		}

		if (startDate && endDate && litePicker) {
			const s = toDate(startDate);
			const e = toDate(endDate);
			if (s && e) commitRange(s, e, { syncPicker: true });
		}

		if (autoShow) {
			autoShowTimer = setTimeout(() => {
				if (destroyed) return;
				if (!startPickerRef?.isConnected) return;
				litePicker?.show();
			}, 100);
		}

		initialMountTimer = setTimeout(
			() => {
				isInitialMount = false;
			},
			autoShow ? 300 : 100
		);
	});

	onDestroy(() => {
		destroyed = true;
		if (autoShowTimer) clearTimeout(autoShowTimer);
		if (initialMountTimer) clearTimeout(initialMountTimer);
		removeDocCallbacks?.();
		const picker = litePicker ? litePicker['ui'] : null;
		removeLitePickerClass();
		litePicker?.destroy();
		if (picker) {
			picker.remove();
		}
	});

	$: {
		const s = formatMMDDYYYY(startDate);
		const e = formatMMDDYYYY(endDate);
		if (s && startDate !== s) startDate = s;
		if (e && endDate !== e) endDate = e;

		if (startDate || endDate) syncMasks();

		if (startDate && endDate) removeError();

		const key = `${startDate ?? ''}|${endDate ?? ''}`;
		if (litePicker && startDate && endDate && key !== lastCommittedRangeKey) {
			const sd = toDate(startDate);
			const ed = toDate(endDate);
			if (sd && ed) {
				litePicker.setDateRange(sd, ed);
				lastCommittedRangeKey = key;
				setTimeout(() => handleCells(), 0);
			}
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
	class="bbDaterange flex flex-col {className} {error ? 'error' : ''} {hideInputs ? 'hidden-inputs' : ''}"
	style="width: {width ? width + 'px' : 'auto'};"
	data-required={required}
	data-filled={startDate && endDate ? 'true' : 'false'}
>
	{#if label}
		<Label text={label} {tip} className={labelClass} />
	{/if}

	<div
		class="b-1 b-r bg-input flex flex-row items-center justify-center gap-1"
		class:opacity-0={hideInputs}
		class:pointer-events-none={hideInputs}
		class:h-0={hideInputs}
		class:overflow-hidden={hideInputs}
		bind:this={pickerContainerRef}
		on:click={() => (interacted = true)}
		on:keyup={(e) => e.key === 'Enter' && (interacted = true)}
		role="button"
		tabindex="0"
	>
		<input tabindex="0" id={startPickerId} class="daterange-input form-control b-0 px-1 {componentClass} {size}" bind:this={sPickerRef} bind:value={sDate} />
		<input class="litepicker-input" bind:this={startPickerRef} bind:value={startDate} on:input={() => (interacted = true)} />
		<span class="bg-input">-</span>
		<input tabindex="0" id={endPickerId} class="daterange-input form-control b-0 px-1 {componentClass} {size}" bind:this={ePickerRef} bind:value={eDate} />
		<input class="litepicker-input" bind:this={endPickerRef} bind:value={endDate} on:input={() => (interacted = true)} />
	</div>
</div>

<style>
	.bbDaterange {
		position: relative;
	}
	.bbDaterange.hidden-inputs {
		height: 0;
		overflow: visible;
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

	:global(.litepicker .container__months .month-item-header select) {
		font-size: 13px !important;
		padding: 2px 4px !important;
	}

	:global(.litepicker .container__months .month-item-header div) {
		gap: 4px;
	}

	:global(.litepicker .container__days .day-item.is-today) {
		background-color: var(--litepicker-is-in-range-color);
	}

	:global(.litepicker .container__days .day-item.is-end-date),
	:global(.litepicker .container__days .day-item.is-start-date.is-flipped),
	:global(.litepicker .container__days .day-item.is-end-date.is-flipped) {
		background-color: #2196f3 !important;
	}

	:global(.litepicker .month-item-header .today-btn) {
		background-color: #f3f4f6 !important;
		color: #4b5563 !important;
		border: 1px solid #d1d5db !important;
	}

	:global(.litepicker .month-item-header .today-btn:hover) {
		background-color: #e5e7eb !important;
		border-color: #9ca3af !important;
	}

	:global(.litepicker .month-item-header .today-btn:active) {
		background-color: #d1d5db !important;
	}

	:global(html[data-theme='dark'] .litepicker .month-item-header .today-btn) {
		background-color: #374151 !important;
		color: #d1d5db !important;
		border-color: #4b5563 !important;
	}

	:global(html[data-theme='dark'] .litepicker .month-item-header .today-btn:hover) {
		background-color: #4b5563 !important;
		border-color: #6b7280 !important;
	}

	:global(html[data-theme='dark'] .litepicker .month-item-header .today-btn:active) {
		background-color: #1f2937 !important;
	}

	:global(.litepicker .litepicker-inline-inputs) {
		border-bottom: 1px solid #e5e7eb !important;
	}

	:global(html[data-theme='dark'] .litepicker .litepicker-inline-inputs) {
		border-bottom: 1px solid #374151 !important;
	}

	:global(.litepicker .litepicker-inline-inputs input) {
		font-size: 13px !important;
	}
</style>
