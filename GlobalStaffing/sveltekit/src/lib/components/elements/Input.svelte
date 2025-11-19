<svelte:options accessors />

<!--
    BBA Input
    Developer: Nejc , 
    Example of use:
        <Input bind:value={propName} label="Phone" />
        <Input bind:value={propName} type="email" required label="Email Address" />

-->
<script lang="ts">
	import { device, hoverClass, runA11yKeyup } from '$lib/services/utilities/general';
	import _ from '$lib/services/utilities/languages';
	import { afterUpdate, beforeUpdate, onDestroy, onMount, createEventDispatcher, tick, type ComponentType } from 'svelte';
	import { Regex } from '$lib/services/utilities/regex';
	import Format, { FormatString, number, shorten } from '$lib/services/utilities/format';
	import { Label, SvgIcon, Checkbox } from '$lib/services/elements';
	import { fade } from 'svelte/transition';
	import Storage, { getUserStorage, setUserStorage } from '$lib/services/utilities/storage';
	import SpinLoader from '$components/loaders/SpinLoader.svelte';
	import Button from './Button.svelte';
	import { sessionSettings } from '$services/utilities/stores';

	const storage = new Storage();

	/* Element options */
	let randomN = Math.floor(Math.random() * 10000);

	export let id = 'bbInput-' + randomN,
		name = 'bbInput-' + randomN,
		type: 'text' | 'date' | 'daterange' | 'password' | 'password-confirm' | 'pin' | 'email' | 'number' | 'search' = 'text',
		inputmode: 'text' | 'search' | 'none' | 'tel' | 'url' | 'email' | 'numeric' | 'decimal' | null | undefined = 'text',
		value: any = null,
		valueUnmasked: any = null,
		label = '',
		tip = '',
		size: 'xs' | 'sm' | 'md' | 'lg' | 'xl' | 'xxl' = 'md', //lg // xl // xxl will change the style to big borderless number input style
		className: string = '',
		elementClass: string = '',
		componentClass: string = '',
		placeholder: string = '',
		format: '' | String | 'currency' | '%' | 'int%' = '', // supported: "currency", "%"
		selectAll: any = undefined,
		onInput: any = undefined,
		onBlur: (() => void) | Promise<void> | undefined = undefined,
		onKeyPress: any = undefined,
		onKeyUp: any = undefined,
		onKeyDown: any = undefined,
		required: boolean | 'silent' | 'ignorePattern' = false, // checks if exist or "silent", "ignorePattern" // silent example: used in password field where user is entering  existing password and required message shouldn't show them password characters limitation error
		pattern: any = undefined,
		rejectPattern: any = undefined,
		preventPattern: any = undefined,
		valueRegexMatch: boolean = false,
		hideErrorMessage: any = undefined,
		min: number | string | Date = 0, // will be used for min number, min date (for expiration date fields)
		max: number | string | Date = 0, // will be used for max number, max date (for expiration date fields)
		step: number | undefined = undefined,
		min18Years = false,
		autoFocus = false,
		disabled = false,
		clearValueOnDisable = false,
		maxYear: number = 0,
		icon = '',
		iconSize: number = 18,
		iconClass = '',
		destroyCleanupValue: any = -999,
		wrapperStyle = '',
		minLength: any = undefined,
		maxLength: any = undefined,
		actionIcon: any = '',
		actionIconClass = '',
		actionIconTip = '',
		actionIconFunction: any = undefined,
		loading = false,
		inErrorState = false,
		allowClipboard = false,
		locked = false;

	export let autoComplete: any = [], // array to search for auto complete
		nativeAutocomplete = true,
		acSelect: any = undefined,
		acConstructor = '',
		acItemMatch: any = false,
		acItemNoMatch: any = !acItemMatch,
		acItemsLabel = '',
		acItem1OptionIcon = '',
		acItem1OptionIconSize = 16,
		acItem1OptionText = '',
		acItem2OptionIcon = '',
		acItem2OptionIconSize = 16,
		acItem2OptionText = '',
		acMobileModalOpen = false,
		acItemDetailsShow: boolean | 'toggle' = false,
		acItemDetailsToggleLabel = 'Details',
		acItemDetailsArrayKey = '',
		acItemDetailsFilter: undefined | Array<Record<string, any>> = undefined,
		actItemDetailsArrayMaxLength = 50,
		acItemDetailsKey = '',
		acItemDetailsMaxLength = 50,
		acItemDetailsMaxLengthReverse = false,
		acItemDetailsWrapClass = '',
		acItemDetailsCoinCodeKey = '';

	let acItemDetailsShowToggle = getUserStorage('acItemDetailsShowToggle') || false;

	let acResults: any = [],
		acMatchedItem: any = undefined,
		acTextKey = 'text',
		acValueKey = 'value',
		acValue2Key = 'value2',
		acTagKey = 'tag',
		processedACArray = [],
		processedACDict: any = {};

	// export let rejectPattern = undefined;
	/* End element options */

	let isMounted: boolean = false,
		refWrapper: any = undefined,
		refInnerWrapper: any = undefined,
		ref: any = undefined,
		acModalPlaceholder: any = undefined,
		refIcon: any = undefined,
		acRef: any = undefined,
		error: boolean = false,
		errorMessage: string,
		prevFormat: '' | String | 'currency' | '%' | 'int%' = '',
		rejectPatternMatch = false,
		prevValue: any = null,
		prevValueUnmasked: any = null,
		prevAutoComplete = [],
		isPasswordConfirmInput = false,
		badFormat = false,
		passwordInput: any = undefined,
		isDate = false,
		inputType = 'text',
		unlocked = false;
	const dispatch = createEventDispatcher();

	$: if (!isMounted && valueUnmasked !== undefined && (value === undefined || value === null)) {
		value = valueUnmasked;
	}

	// $: if (!required && error && !badFormat) {
	// 	error = false;
	// }

	$: if (clearValueOnDisable && disabled && value) {
		value = '';
		valueUnmasked = '';
	}

	//format changes ... example currency change
	$: if (format != '') {
		setTimeout(async () => {
			await handleFormat(false);
		}, 30);
	}

	// Clear if value unmasked set to none
	$: if (isMounted && valueUnmasked !== prevValueUnmasked && ref && !programmaticUpdate) {
		programUpdate();

		if (value === prevValue && prevValueUnmasked !== valueUnmasked && (valueUnmasked === '' || valueUnmasked === null)) {
			handleFormat(true);
		}

		if (ref && value === prevValue && prevValueUnmasked !== valueUnmasked && !userInputInteraction) {
			// WHEN VALUEUNMASKED IS UPDATED PROGRAMATICALLY, CASE: PREFILL AMOUNTS IN PAYMENT WIZARD
			updateByValue(valueUnmasked);
			handleFormat(false, true);
		}
	}

	$: if (autoComplete.length && prevAutoComplete.length != autoComplete.length) {
		initAutoComplete();
		scanAC(everFocused);
		recoverSelected();
		prevAutoComplete.length = autoComplete.length;
	}

	const recoverSelected = () => {
		if (acSelect !== undefined && value !== undefined && autoComplete.length) {
			const findItem = autoComplete.find((i) => i.id === acSelect) ?? undefined;
			if (findItem) {
				// value = findItem[acValueKey];
				// value = findItem[acValueKey];
				handleAutoCompleteSelect(findItem);
			}
		}
	};

	$: if (acOpen) {
		document.addEventListener('click', documentClick, true);
		document.addEventListener('mousedown', clickOutsideComponent, true);
		document.addEventListener('mousedown', scrollBarClick, true);
	} else {
		document.removeEventListener('click', documentClick, true);
		document.removeEventListener('mousedown', clickOutsideComponent, true);
		document.removeEventListener('mousedown', scrollBarClick, true);
	}

	// checks on cycle update if component was in error state (cases where binded to data object updates it runs a new cycle on all binded components)
	let hadErrorState = false,
		picker,
		userInputInteraction = false, // if user changed the input, not program
		programmaticUpdate = false, // if user changed the input, not program
		acOpen = false,
		scrollBar: any = undefined,
		scrollBarClicked = false,
		everFocused = false,
		acMobileModalComponent: ComponentType;

	let uiTmr: NodeJS.Timeout,
		piTmr: NodeJS.Timeout,
		mask: any,
		fixTmr: NodeJS.Timeout,
		unmaskTmr: NodeJS.Timeout,
		acTmr: NodeJS.Timeout,
		time = 50;

	/* LIFECYLE METHODS */
	onMount(async () => {
		if (typeof value === 'object') {
			if (ref && !ref.value && valueUnmasked !== undefined) {
				ref.value = valueUnmasked;
			}
		} else {
			if (!value && valueUnmasked !== undefined) value = valueUnmasked;
		}
		if (icon) {
			ref.style.paddingLeft = 15 + iconSize + 'px';
		}
		if (ref) {
			if (acSelect) {
				scanAC(false, true);
			}
			if (autoFocus) {
				setTimeout(() => {
					if (ref) {
						ref.focus({ preventScroll: true });
						if (inputType == 'number' && (value || valueUnmasked)) {
							setTimeout(() => {
								ref.select();
							}, 100); // timeout so imask can initiate safely, which will deselect automatically
						}
					}
				}, 0);
			}
			if (ref) {
				let passFields = ref.parentElement.parentElement.parentElement.querySelectorAll("input[type='password']");
				passwordInput = passFields[passFields.length - 2]; // takes length - 1 field (2 in count) because sometimes there can be 3 password fields (old,new,confirm). Validate logic also checks the same
			}
		}

		isMounted = true;
	});

	onDestroy(() => {
		isMounted = false;
		if (destroyCleanupValue !== -999) {
			value = destroyCleanupValue;
			valueUnmasked = destroyCleanupValue;
		}

		const _picker = picker ? picker['ui'] : null;
		if (picker) {
			picker?.destroy();
			_picker?.remove();
		}
	});
	beforeUpdate(() => {
		if (ref && ref.classList.contains('error')) {
			hadErrorState = true;
		}
		if (value && typeof value == 'string' && (value.includes('  ') || (pattern && !value.match(pattern)))) {
			hadErrorState = true;
		}
	});
	afterUpdate(async () => {
		if ($$props.value === undefined && $$props.valueUnmasked !== undefined && format === '') {
			valueUnmasked = value;
		}
		console.log('afterUpdate-input');
		handleMultiSpace();
		if (prevValue !== $$props.value && $$props.value) {
			checkFormatDate(false);
		}

		prevValue = value;
		prevValueUnmasked = valueUnmasked;

		// Synchronize valueUnmasked with value when no formatting is applied
		if (isMounted && format === '' && value !== valueUnmasked && $$props.value !== undefined) {
			valueUnmasked = value;
		}

		if (hadErrorState) {
			hadErrorState = errorHandler();
		}

		handleMax();
	});

	/* SET TYPE */
	const setType = (node: any) => {
		node.type = type;
		if (type == 'pin') {
			node.type = 'number';
			inputType = 'number';
		}

		if (type == 'password-confirm') {
			isPasswordConfirmInput = true;
			node.type = 'password';
			type = 'password';
		}

		if (format && (format == 'currency' || format.toLowerCase().startsWith('currency-'))) {
			inputType = 'number';
		}
	};

	const checkFormatDate = (importing: boolean) => {
		/* DATE TYPE - IMPORT CALENDAR */
		if ($$props.type == 'date' || (ref && ref.getAttribute('aria-current') == 'date') || isDate || format == 'date') {
			isDate = true;
			if (!value && valueUnmasked) {
				value = valueUnmasked;
			}
			type = 'text'; // resets to text because if date type, browser will force its own calendar component
			if (value && !value.startsWith('000')) {
				value = new Date(value).toLocaleDateString('en-US', {
					year: 'numeric',
					month: '2-digit',
					day: '2-digit'
				});
			} else if (value && value.startsWith('000')) {
				value = '';
			}

			valueUnmasked = value;

			if (picker) {
				const pickerValueDate = new Date(picker.getDate()?.dateInstance ?? '') ?? undefined;
				const valueDate = new Date(value) ?? undefined;
				const isDateValid = valueDate && !isNaN(valueDate.getTime());
				if (isDateValid) {
					if (!pickerValueDate || pickerValueDate.getTime() !== valueDate.getTime()) {
						// parsedValue format must be  `${MM}/${DD}/${YYYY}`
						const MM = ('0' + (valueDate.getMonth() + 1)).slice(-2);
						const DD = ('0' + valueDate.getDate()).slice(-2);
						const YYYY = valueDate.getFullYear();
						const parsedValue = `${MM}/${DD}/${YYYY}`;
						console.log('parsedValue', label, parsedValue);
						picker.setDate(parsedValue.toString());
					}
				}
			}

			if (importing) {
				import('litepicker').then((res) => {
					import('litepicker/dist/plugins/mobilefriendly');
					let litepicker = res.default;
					let _startDate = value;
					let _today = new Date();
					let currentYear = _today.getFullYear();
					let _maxYear = currentYear + maxYear,
						_minYear = currentYear - 100,
						_setTop = true && $device.desktop;

					if (_startDate && !_startDate.startsWith('000') && _maxYear < currentYear) {
						_startDate = _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear;
					}
					const element = <HTMLElement>document.querySelector('#' + id);
					if (element) {
						picker = new litepicker({
							element,
							format: 'MM/DD/YYYY',
							minDate: min || undefined,
							maxDate: max || undefined,
							plugins: ['mobilefriendly'],
							startDate: _startDate ? (_startDate ? _startDate : _today) : '',
							allowRepick: true,
							dropdowns: {
								minYear: _minYear,
								maxYear: _maxYear,
								years: true,
								months: true
							},
							lang: 'en-US',
							setup: (picker) => {
								picker.on('selected', (date) => {
									let { dateInstance } = date;
									// value = new Date(dateInstance).toLocaleDateString($accountLocale.locale);
									let d = new Date(dateInstance);
									let MM = ('0' + (d.getMonth() + 1)).slice(-2);
									let DD = ('0' + d.getDate()).slice(-2);
									let YYYY = d.getFullYear();
									value = `${MM}/${DD}/${YYYY}`;
									valueUnmasked = value;
									let event_input = new Event('input');
									ref.dispatchEvent(event_input);
									errorHandler();
								});
								picker.on('before:click', (target) => {
									_setTop = false;
								});
								picker.on('render', (ui) => {
									let div = document.createElement('div'),
										btnToday = document.createElement('button'),
										btnClear = document.createElement('button'),
										btnClose = document.createElement('button'),
										tmrTop;

									ui.classList.add('position-fixed');
									clearTimeout(tmrTop);
									tmrTop = setTimeout(() => {
										if (_setTop) {
											ui.style.top = parseInt(ui.style.top) - window.scrollY + 'px';
										}
									}, 10);

									div.className = 'container__footer d-flex jc-between';
									btnToday.innerText = 'Today';
									btnToday.type = 'button';
									btnToday.className = 'button-today';
									btnToday.addEventListener('click', (evt) => {
										evt.preventDefault();
										let _today = new Date();
										let MM = ('0' + (_today.getMonth() + 1)).slice(-2);
										let DD = ('0' + _today.getDate()).slice(-2);
										let YYYY = _today.getFullYear();
										value = `${MM}/${DD}/${YYYY}`;
										valueUnmasked = value;
										picker.setDate(value);
										picker.hide();
									});

									btnClear.innerText = 'Clear';
									btnClear.type = 'button';
									btnClear.className = 'reset-button';
									btnClear.addEventListener('click', (evt) => {
										evt.preventDefault();
										picker.clearSelection();
									});

									btnClose.innerText = 'Close';
									btnClose.type = 'button';
									btnClose.className = 'button-cancel';

									div.appendChild(btnClear);
									div.appendChild(btnToday);
									div.appendChild(btnClose);
									ui.appendChild(div);
								});
								picker.on('hide', () => {
									_setTop = true && $device.desktop;
								});
							}
						});
					}
				});
			}
		} else if (type == 'daterange' || (ref && ref.getAttribute('aria-current') == 'date') || isDate) {
			isDate = true;
			type = 'text';
			if (value && !value.startsWith('000')) {
				value = new Date(value).toLocaleDateString('en-US', {
					year: 'numeric',
					month: '2-digit',
					day: '2-digit'
				});
			} else if (value && value.startsWith('000')) {
				value = '';
			}
			valueUnmasked = value;
		}
	};

	checkFormatDate(true);

	const userInteracted = () => {
		// USER WAS TYPING INTO INPUT
		userInputInteraction = true;
		clearTimeout(uiTmr);
		uiTmr = setTimeout(() => {
			userInputInteraction = false;
		}, 100);

		// Update valueRegexMatch when user is typing
		if (pattern && value) {
			valueRegexMatch = !!value.match(pattern);
			// Clear error state when pattern matches during typing
			if (valueRegexMatch && error) {
				error = false;
				badFormat = false;
				errorMessage = '';
			}
		} else {
			valueRegexMatch = false;
		}

		if (maxLength) {
			if (value && value.length > maxLength) {
				value = value.substring(0, maxLength);
			}
		}
	};

	const programUpdate = () => {
		// USER DID NOT TYPE INTO INPUT. INPUT WAS UPDATED PROGRAMATICALLY
		programmaticUpdate = true;
		clearTimeout(piTmr);
		piTmr = setTimeout(() => {
			programmaticUpdate = false;
		}, 100);
	};

	const handleFormat = async (clear: any, reformat = false) => {
		if (!ref) return;
		if (format != '') {
			if (!clear && prevFormat == format && mask && !reformat) return;
			if (format && format != 'date') {
				if (ref && ref.dataset && ref.dataset.imask) {
					const event = new CustomEvent('IMASKUpdate', { detail: { format, clear, update: prevFormat != format, input: true } });
					ref.dispatchEvent(event);
				} else {
					mask = new Format().Currency(ref, format, true);
				}
			}
			if (ref && ref.getAttribute('listener') !== 'true') {
				ref.addEventListener('IMASK_UPDATED_UPDATEREF', (event: any) => {
					formatFix();
					bindUnmasked();
				});
			}
			prevFormat = format;
		}
	};

	const updateByValue = (value: any) => {
		if (ref && value !== undefined) {
			ref.value = value;
		}
	};

	/* HIGHLIGHT ON INPUT FOCUS OPTION */
	const highlightOnFocus = () => {
		if (selectAll && (value !== '' || valueUnmasked || valueUnmasked === 0 || valueUnmasked === '0')) {
			ref.select();
		}
	};

	const errorOnBlur = () => {
		if (type == 'date' || (ref != null && ref.getAttribute('aria-current') == 'date')) {
			time = 300;
		}
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			errorHandler();
			if (rejectPattern && rejectPatternMatch) {
				handleRejectPatternError();
			}
		}, time);
	};

	const handleRejectPatternError = () => {
		dispatch('rejectPattern');
	};

	const handleMax = () => {
		if ((type === 'number' || inputmode === 'decimal') && typeof max === 'number' && max > 0 && valueUnmasked && number(valueUnmasked) > max) {
			error = true;
			errorMessage = 'Value cannot exceed ' + max;
			inErrorState = error;
			return error;
		}
	};

	const errorHandler = () => {
		inErrorState = false;
		if (!value && !rejectPattern && required != 'silent' && required !== 'ignorePattern' && required !== false) {
			error = false;
			errorMessage = '';
		} else if (typeof value === 'string' && value.includes('  ')) {
			error = true;
			errorMessage = 'Multiple spaces are not allowed';
		} else if (pattern && value && !value.match(pattern) && required !== 'ignorePattern') {
			error = true;
			badFormat = true; // setting format error if pattern is not match even its not required field
			valueRegexMatch = false;
		} else if (pattern && value) {
			valueRegexMatch = !!value.match(pattern);
			// Clear error state when pattern matches
			if (valueRegexMatch) {
				error = false;
				badFormat = false;
				errorMessage = '';
			}
		} else if (type == 'email') {
			const email = Regex.Email();
			if (email && typeof email !== 'string') {
				error = !email.test(value);
				badFormat = !email.test(value);
			}
			const message = Regex.Email(true);
			if (message && typeof message === 'string' && error) {
				errorMessage = message;
			} else {
				errorMessage = '';
			}
		} else if (type == 'pin') {
			const pin = Regex.Pin();
			if (pin && typeof pin !== 'string') {
				error = !pin.test(value);
			}
		} else if (type == 'password') {
			if (required == 'ignorePattern') {
				if (!value) {
					error = true;
				} else {
					error = false;
					errorMessage = '';
					if (ref) {
						ref.setAttribute('maxlength', null);
					}
				}
			} else {
				if (!isPasswordConfirmInput) {
					const password = Regex.Password();
					if (password && typeof password !== 'string') {
						error = !password.test(value);
					}
					if (error) {
						if (!hideErrorMessage) {
							errorMessage = _.GetError('strongPassword') || '';
						}
					} else {
						errorMessage = '';
					}
				} else {
					if (passwordInput && passwordInput.value != value) {
						error = true;
						if (!hideErrorMessage) {
							errorMessage = 'Passwords must match';
						}
					} else {
						error = false;
						errorMessage = '';
					}
				}
			}
		} else if (value && (max || min) && (type == 'date' || (ref && ref.getAttribute('aria-current') == 'date') || isDate)) {
			// console.log(value)
			let vDate = new Date(value).getTime();
			let mDate = max ? new Date(max).getTime() : min ? new Date(min).getTime() : 0;

			if (max) {
				error = vDate > mDate ? true : false;
			} else if (min) {
				error = vDate < mDate ? true : false;
			}
		} else {
			if (value && rejectPattern) {
				let re = new RegExp(rejectPattern);
				if (re.test(value)) {
					error = true;
					rejectPatternMatch = true;
				} else {
					error = false;
					rejectPatternMatch = false;
				}
			} else {
				error = false;
				errorMessage = '';
				if (ref) {
					ref.setAttribute('maxlength', null);
				}
			}
		}
		if (minLength) {
			if (value) {
				if (value.length < minLength) {
					error = true;
					if (minLength == maxLength) {
						errorMessage = 'Value must be ' + minLength + ' digits long.';
					} else {
						errorMessage = 'Value should be min ' + minLength + ' and max ' + maxLength + ' symbols';
					}
				} else {
					error = false;
					errorMessage = '';
				}
			}
		}
		if (maxLength) {
			if (value) {
				if (value.length > maxLength) {
					error = true;
					if (minLength == maxLength) {
						errorMessage = 'Value must be ' + minLength + ' digits long.';
					} else {
						errorMessage = 'Value should be min ' + minLength + ' and max ' + maxLength + ' symbols';
					}
				} else {
					if (minLength && error) {
						error = error;
						errorMessage = errorMessage;
					} else {
						error = false;
						errorMessage = '';
					}
				}
			}
		}

		if (min18Years) {
			let vDate = new Date(value).getTime();
			let nowDate = new Date().getTime();

			let ageDifMs = nowDate - vDate;
			let ageDate = new Date(ageDifMs); // miliseconds from epoch
			let age = Math.abs(ageDate.getUTCFullYear() - 1970);
			console.log(age);
			if (age < 18) {
				error = true;
				errorMessage = 'User must be at least 18 years old!';
			} else {
				error = false;
			}
		}

		inErrorState = error;

		handleMax();
		return error;
	};

	// FORCE CLEAN MULTISPACE
	const handleMultiSpace = () => {
		if (!required && !autoComplete.length && value && !disabled && typeof value.includes == 'function' && value.includes('  ')) {
			// required already has it's own checks for this. only for non-required inputs
			value = value.replace(/\s\s+/g, ' ');
		}
	};

	const formatFix = () => {
		if (!ref) return;
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			if (!ref) return;
			value = ref.value;
			dispatch('maskUpdated');
		}, 300);
	};

	const bindUnmasked = () => {
		if (!ref) return;
		clearTimeout(unmaskTmr);
		unmaskTmr = setTimeout(() => {
			if (!ref) return;
			// console.log('bindUnmasked valueUnmasked', valueUnmasked);
			valueUnmasked = ref.getAttribute('value-nomask');
		}, 10);
	};

	const handleDateInputKeyPress = (node: any) => {
		node.stopPropagation();
		node.preventDefault();
	};

	const handleKeyPress = (node: any) => {
		if (node.key == 'Enter') {
			dispatch('enterKey');
			node.stopPropagation();
			node.preventDefault();
			acOpen = false;
		}
	};

	const handleKeyUp = (node: any) => {
		if (!node) return;

		if (node.key == 'Escape') {
			acOpen = false;
			return;
		}

		scanAC();
	};

	const scanAC = async (open = true, clearValue = false) => {
		clearTimeout(acTmr);
		acTmr = setTimeout(() => {
			if (autoComplete.length && value != undefined && value !== '') {
				// processedACArray.filter((i) => i.indexOf(value) > -1);
				let results = Object.keys(processedACDict).filter((key) => processedACDict[key].indexOf(value.toLowerCase()) > -1);
				acResults = results.map((i) => autoComplete[i]);
				// if (acResults.length == 1 && value === acResults[0][acTextKey]) {
				acMatchedItem = acResults.find((i) => i[acTextKey] === value);
				console.log(acMatchedItem);
				if (acResults.length && acMatchedItem) {
					acItemMatch = true;
					acItemNoMatch = false;
					dispatchACMatch(true);
					if (acMatchedItem[acValueKey]) {
						acSelect = acMatchedItem[acValueKey];
					} else {
						acSelect = acResults[0][acTextKey];
					}
				} else {
					/* if input mounted with value existing and matching, pass it */
					if (acResults && acMatchedItem) {
						acItemMatch = true;
						acItemNoMatch = false;
						dispatchACMatch(true);
						acSelect = acResults[0][acValueKey];
					} else {
						acItemMatch = false;
						acItemNoMatch = true;
						dispatchACMatch(false);
						acSelect = undefined;
						if (clearValue) {
							value = undefined;
						}
					}
				}
				if (open && (acResults.length || $$slots.acTop)) {
					acOpen = true;
				} else {
					acOpen = false;
				}
			} else {
				acMatchedItem = undefined;
				acItemMatch = false;
				acItemNoMatch = undefined;
				dispatchACMatch(false);
				if (open) {
					acResults = autoComplete;
					acOpen = true;
				} else {
					acResults = [];
					acOpen = false;
				}
			}
		}, 20);
	};

	const handlePassTyping = () => {
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			if (!isPasswordConfirmInput) {
				const password = Regex.Password();
				if (password && typeof password !== 'string') {
					error = !password.test(value);
				}
				if (error) {
					errorMessage = _.GetError('strongPassword') || '';
				}
			} else {
				if (passwordInput && passwordInput.value != value) {
					error = true;
					errorMessage = 'Passwords must match';
				} else {
					error = false;
					errorMessage = '';
				}
			}
		}, 300);
	};

	const handlePinTyping = () => {
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			const pin = Regex.Pin();
			if (pin && typeof pin !== 'string') {
				error = !pin.test(value);
			}
			if (error) {
				errorMessage = 'Pin should be min 4 and max 6 digits of Numbers Only';
			}
		}, 300);
	};

	const handlePreventPattern = () => {
		if (value !== '') {
			return (value = value.toString().replace(preventPattern, ''));
		}
	};

	const handleAutoCompleteSelect = (item: any) => {
		if (!item) return;
		if (acConstructor) {
			if (item[acValueKey]) {
				acSelect = item[acValueKey];
			} else {
				acSelect = item[acTextKey];
			}
			value = item[acTextKey];
		} else {
			acSelect = item;
			// value = item;
		}
		console.log(acSelect, value);
		// value = item[acTextKey];
		acItemMatch = true;
		acItemNoMatch = false;
		dispatchACMatch(true);
		acResults = [];
		dispatch('select', { acSelect });
		if (acMobileModalOpen) {
			closeACMobileModal();
		}
	};

	let acmatchtmr;
	const dispatchACMatch = (match) => {
		clearTimeout(acmatchtmr);
		acmatchtmr = setTimeout(() => {
			if (match) {
				dispatch('acItemMatch');
			} else {
				dispatch('acItemNoMatch');
			}
		}, 50);
	};

	/* autocomplete dropdown */
	const initAutoComplete = () => {
		if (autoComplete.length) {
			processedACArray = autoComplete.map((i: any) => Object.values(i).toString().toLowerCase());
			processedACDict = Object.assign({}, processedACArray);

			const showDetails = storage.getCookie(`${id}_acdetai`);
			if (showDetails === '1') {
				acItemDetailsShowToggle = true;
			}
		}

		if (acConstructor != '') {
			let icArr = acConstructor.split(',');
			for (let c of icArr) {
				let cRepl = c.split(':')[1];
				c = c.split(':')[0];
				switch (c) {
					case 'text':
						acTextKey = cRepl;
						if (autoComplete.length > 0 && autoComplete[0][acTextKey] == undefined) {
							acTextKey = 'text';
						}
						break;
					case 'value':
						acValueKey = cRepl;
						if (autoComplete.length > 0 && autoComplete[0][acValueKey] == undefined) {
							acValueKey = 'value';
						}
						break;
					case 'value2':
						acValue2Key = cRepl;
						if (autoComplete.length > 0 && autoComplete[0][acValue2Key] == undefined) {
							acValue2Key = 'value2';
						}
						break;
					case 'tag':
						acTagKey = cRepl;
						if (autoComplete.length > 0 && autoComplete[0][acTagKey] == undefined) {
							acTagKey = 'tag';
						}
						break;
				}
			}
		}
	};

	const createScrollBar = (node: any) => {
		if ($device.desktop) {
			import('smooth-scrollbar').then((module) => {
				module.default.attachStyle();
				scrollBar = new module.default(node, { alwaysShowTracks: true, continuousScrolling: false });
				if (acResults.length > 8) {
					if (value) {
						let scrollC = ref.querySelector('.scroll-content');
						if (!scrollC) return;
						let activeItem = scrollC.querySelector('.active');
						if (activeItem && !scrollC.querySelector('.gs_cm_item').classList.contains('active')) {
							scrollBar.scrollTo(0, activeItem.offsetTop, 0);
						}
					}
				}
			});
		}
	};

	const destroyScrollBar = () => {
		if (scrollBar != undefined) {
			scrollBar.constructor.detachStyle();
			scrollBar.destroy();
			scrollBar = undefined;
		}
	};

	const clickOutsideComponent = (event: any) => {
		if (!event || acMobileModalOpen) return;
		let t = event.target;
		if (t && ref && t != refWrapper && t.id != 'bbI' + id && !event.target.closest('#bbI' + id)) {
			acOpen = false;
		}
	};

	/* document event to detect clicks outside element, will close context menu */
	const documentClick = (event: any) => {
		if (acMobileModalOpen) return;
		try {
			if (
				event.target &&
				ref &&
				((!scrollBarClicked &&
					ref != event.target &&
					!event.target.closest('#' + id) &&
					!event.target.classList.contains('bbInput_ac_i') &&
					!event.target.closest('.bbInput_ac_i') &&
					!event.target.classList.contains('bbInput_ac_reset') &&
					!event.target.closest('.bbInput_ac_reset')) ||
					event.target.classList.contains('gs_cm_item') ||
					event.target.closest('.gs_cm_item'))
			) {
				setTimeout(() => {
					acOpen = false;
					destroyScrollBar();
					errorHandler();
				}, 50);
			}
			// always set to false on any click
			scrollBarClicked = false;
		} catch (ex) {
			console.log(ex);
		}
	};

	const scrollBarClick = (event: any) => {
		if (event.target.classList.contains('scrollbar-thumb')) {
			scrollBarClicked = true;
		}
	};

	const handleACStart = async (config = { showAll: false }) => {
		if (acOpen) return;
		everFocused = true;

		if (autoComplete.length && value != undefined && value !== '' && processedACDict && acTextKey) {
			let results = Object.keys(processedACDict).filter((key) => processedACDict[key].indexOf(value.toLowerCase()) > -1);
			acResults = results.map((i) => autoComplete[i]);
			acMatchedItem = acResults.find((i) => i[acTextKey] === value);
		}

		if ($device.desktop) {
			if (autoComplete.length && !acOpen) {
				acOpen = true;
				if (config.showAll) {
					acResults = autoComplete;
				} else {
					if (!acResults.length) {
						acResults = autoComplete;
					}
				}
			}
		} else if (!$device.desktop && autoComplete.length) {
			if (!acMobileModalOpen) {
				await import('../modals/ModalHandler.svelte').then((res) => {
					acMobileModalComponent = res.default;
					acMobileModalOpen = true;
				});
				while (!acModalPlaceholder) {
					await new Promise((resolve) => setTimeout(resolve, 10));
				}
				let refH = refWrapper.clientHeight;
				refWrapper.style.minHeight = refH + 'px';
				if (acModalPlaceholder) {
					acModalPlaceholder.appendChild(refInnerWrapper);
					acModalPlaceholder.appendChild(acRef);
				}
				acOpen = true;
				if (!acResults.length) {
					acResults = autoComplete;
				}
				setTimeout(() => {
					if (ref) {
						ref.focus();
						scanAC(true);
					}
				}, 100);
			}
		}
	};

	const handleACOption = async (item: any, number: 1 | 2) => {
		if (number === 1) {
			dispatch('acItem1OptionClick', { ...item });
		} else {
			dispatch('acItem2OptionClick', { ...item });
		}
		acOpen = true;
	};

	const resetToACItems = async () => {
		if (acOpen) {
			acOpen = false;
			acResults = [];
			if (!$device.desktop) {
				closeACMobileModal();
			}
		} else {
			handleACStart({ showAll: true });
		}
	};

	const closeACMobileModal = async () => {
		refWrapper.style.minHeight = '';
		refWrapper.appendChild(refInnerWrapper);
		refWrapper.appendChild(acRef);
		acMobileModalOpen = false;
		acOpen = false;
	};

	const handleDivKeyUp = (e: any) => runA11yKeyup(e, actionIconFunction);
	const handleSpanKeyUp = (e: any) => {
		runA11yKeyup(e, resetToACItems);
	};

	const handleInputKeyPress = (node: any) => handleDateInputKeyPress(node);
	const handleInputKeyUp = (node: any) => handleKeyUp(node);

	const handleAcItemDetailsShow = () => {
		setUserStorage('acItemDetailsShowToggle', acItemDetailsShowToggle);
	};

	// const handlePaste = (e: any) => {
	// 	// value = handlePasteDecimal(e.clipboardData.getData('text'));
	// 	// ref.value = value;
	// 	if (onInput) {
	// 		onInput(e);
	// 	}
	// };
</script>

<div id={'bbI' + id} bind:this={refWrapper} class="bbInput d-flex flex-column w100 p-r {className != '' ? ' ' + className : ''}" class:isAC={autoComplete.length} style={wrapperStyle}>
	{#if label != ''}
		<Label text={required && !label.endsWith('*') ? label + ' *' : label} {tip} />
	{/if}

	<div bind:this={refInnerWrapper} class="bbInput_i d-flex w100 p-r {elementClass}" class:isACMobile={acMobileModalComponent}>
		{#if icon && ref}
			<div class="bbInput_icon d-flex p-a {iconClass} transform-y--50" bind:this={refIcon} style="top:50%;">
				<SvgIcon {icon} size={iconSize || undefined} />
			</div>
		{/if}
		{#if actionIcon && actionIconFunction}
			<div class="bbInput_iconAction d-flex p-a {actionIconClass} transform-y--50" role="button" tabindex="0" on:keyup={handleDivKeyUp} on:click={actionIconFunction} style="top:50%;">
				<SvgIcon data-tip={actionIconTip} icon={actionIcon} size={iconSize || undefined} />
			</div>
		{/if}

		{#if autoComplete.length}
			<span
				class:disabled
				class="bbInput_ac_reset d-flex ai-c jc-c h100-b p-a c-p h-default b-r"
				style="right:1px; top:1px; width:50px"
				role="button"
				tabindex="0"
				on:keyup={handleSpanKeyUp}
				on:click|preventDefault|stopPropagation={resetToACItems}
				in:fade={{ duration: 100 }}
			>
				<SvgIcon icon={acOpen ? 'arrow-up' : 'arrow-down'} size={14} />
			</span>
		{/if}

		{#if loading}
			<SpinLoader className="position-absolute transform-y--50 top-50 z2 transform-x--50" size={16} style="right: auto; left:{ref?.clientWidth - 28}px;" />
		{/if}

		<input
			{id}
			name={id != '' && !id.startsWith('bbInput') && name.startsWith('bbInput') ? id : name}
			{inputmode}
			use:setType
			on:focus={highlightOnFocus || undefined}
			on:focus={autoComplete.length ? () => handleACStart() : undefined}
			on:blur={errorOnBlur || undefined}
			on:blur={onBlur || undefined}
			class="form-control{componentClass != '' ? ' ' + componentClass : ''} {size}  {actionIcon !== '' ? 'bbInput_withActionIcon' : ''}"
			class:error
			bind:this={ref}
			bind:value
			on:input={ref ? userInteracted : undefined}
			on:input={format && ref ? formatFix : undefined}
			on:click={autoComplete.length ? () => handleACStart() : undefined}
			on:input={format && ref ? bindUnmasked : undefined}
			on:input={(type == 'password' || type == 'password-confirm') && required && required != 'silent' && required != 'ignorePattern' ? handlePassTyping : undefined}
			on:input={type == 'pin' && required && required != 'silent' ? handlePinTyping : undefined}
			on:input={onInput || undefined}
			on:paste={onInput || undefined}
			on:input={preventPattern ? handlePreventPattern : undefined}
			on:keypress={handleKeyPress || undefined}
			on:keydown={isDate ? handleInputKeyPress : undefined}
			on:keypress={onKeyPress || undefined}
			on:keyup={autoComplete.length > 0 ? handleInputKeyUp : undefined}
			on:keyup={onKeyUp || undefined}
			on:keydown={onKeyDown || undefined}
			disabled={disabled || (locked && !unlocked) || undefined}
			{placeholder}
			data-pattern={pattern}
			aria-disabled={disabled || undefined}
			aria-current={isDate ? 'date' : undefined}
			data-required={required}
			data-valuemax={max || undefined}
			data-valuemin={min || undefined}
			aria-invalid={rejectPatternMatch || undefined}
			autocomplete={!nativeAutocomplete || autoComplete.length > 0 ? `ignore-${randomN}` : undefined}
			data-formaterror={error}
			data-type={inputType}
			{...$$restProps}
			minlength={minLength}
			maxlength={maxLength}
			class:loading
		/>

		{#if locked && !unlocked}
			<div class="d-flex ms-1">
				<span class="btn btn-default wire btn-{size} fs80 t-6 c-p" on:click={() => (unlocked = true)}>
					<SvgIcon icon="unlock-alt" size={8} />
					Unlock
				</span>
			</div>
		{/if}
		{#if allowClipboard && value}
			<div class="d-flex ms-1">
				<Button clipboard={value} kind="default" tip="Copy to clipboard" {size} icon="clipboard" iconSize={12} />
			</div>
		{/if}
	</div>

	{#if (isMounted && acOpen) || ($device.mobile && autoComplete.length)}
		<div bind:this={acRef} class="bbInput_ac wfc minW100 d-flex flex-column gap-0">
			{#if acOpen}
				<!-- wrapped in always existing div because of potential store binds to this slot in a component -->
				<div class="i_ac_t" class:ni={acItemMatch} style={acItemMatch ? 'display:none;' : ''}>
					<slot name="acTop" />
				</div>
				{#if acResults.length}
					<div class="flex-1 bbInput_ac_i" use:createScrollBar>
						<div class="scroll-content">
							{#if (acItemsLabel || acItemDetailsShow) && acResults.length}
								<div class="d-flex jc-between ai-c">
									{#if acItemsLabel}
										<Label text={acItemsLabel} className="gs_cm_ac_lbl fs80 m0 px-3 py-2" />
									{/if}

									{#if acItemDetailsShow === 'toggle'}
										<div class="d-flex me-3">
											<Checkbox text={acItemDetailsToggleLabel} size="sm" bind:checked={acItemDetailsShowToggle} on:change={handleAcItemDetailsShow} />
										</div>
									{/if}
									<!-- {#if $$slots.acItemsLabelRight}
										<div class="me-3 d-flex">
											<slot name="acItemsLabelRight" />
										</div>
									{/if} -->
								</div>
							{/if}
							{#each acResults as acItem}
								<span
									class="gs_cm_item px-3 py-3 py-lg-2 lh-sm c-p flex-column wfc minW100 d-flex gap-1 jc-c ai-s"
									class:bg-default={acMatchedItem && acMatchedItem[acValueKey] === acItem[acValueKey]}
									on:click={() => handleAutoCompleteSelect(acItem)}
									on:keypress={() => handleAutoCompleteSelect(acItem)}
									use:hoverClass
									role="button"
									tabindex="0"
								>
									<div class="d-flex w100 wfc minW100 d-flex gap-2 flex-row jc-s ai-c">
										{#if acConstructor}
											{acItem[acTextKey]}
											{#if acItem[acValue2Key]}
												<span class="dn-i">{acItem[acValue2Key]}</span>
											{/if}
											{#if acItem[acTagKey]}
												<span class="bg-default br-100 t-6 fs75 px-2 py-1 tt-c">{acItem[acTagKey]}</span>
											{/if}
										{:else}
											{acItem}
										{/if}

										<span class="c-p ms-auto hc-listener d-flex flex-row gap-2">
											{#if acItem1OptionIcon || acItem1OptionText}
												{#if acItem1OptionIcon}
													{#if $device.desktop}
														<span
															data-tip={acItem1OptionText ? acItem1OptionText : undefined}
															on:click|preventDefault|stopPropagation={() => handleACOption(acItem, 1)}
															on:keyup={(e) => {
																if (e.key === 'Enter') {
																	handleACOption(acItem, 1);
																}
															}}
															role="button"
															tabindex="0"
														>
															<SvgIcon icon={acItem1OptionIcon} size={acItem1OptionIconSize} />
														</span>
													{/if}
												{/if}
											{/if}

											{#if acItem2OptionIcon || acItem2OptionText}
												{#if acItem2OptionIcon}
													{#if $device.desktop}
														<span
															data-tip={acItem2OptionText ? acItem2OptionText : undefined}
															on:click|preventDefault|stopPropagation={() => handleACOption(acItem, 2)}
															on:keyup={(e) => {
																if (e.key === 'Enter') {
																	handleACOption(acItem, 2);
																}
															}}
															role="button"
															tabindex="0"
														>
															<SvgIcon icon={acItem2OptionIcon} size={acItem2OptionIconSize} />
														</span>
													{/if}
												{/if}
											{/if}
										</span>
									</div>

									{#if acItemDetailsShowToggle}
										<div class="d-flex gap-1 maxW100 wrap flex-wrap">
											{#if acItemDetailsArrayKey && Array.isArray(acItem[acItemDetailsArrayKey])}
												{#each acItem[acItemDetailsArrayKey].filter((detail) => {
													if (!acItemDetailsFilter) return true;
													return acItemDetailsFilter.every((filterObj) => {
														return Object.entries(filterObj).every(([key, value]) => detail[key] === value);
													});
												}) as detail, i}
													{#if detail && detail[acItemDetailsKey] && i < actItemDetailsArrayMaxLength}
														<span class="d-flex ai-c jc-c gap-1 {acItemDetailsWrapClass}">
															{#if acItemDetailsCoinCodeKey && detail[acItemDetailsCoinCodeKey]}
																<SvgIcon size={14} coinCode={detail[acItemDetailsCoinCodeKey]} showCoinCode={false} />
															{/if}
															{shorten(detail[acItemDetailsKey], acItemDetailsMaxLength, acItemDetailsMaxLengthReverse)}
														</span>
													{/if}
												{/each}
												{#if acItem[acItemDetailsArrayKey].length > actItemDetailsArrayMaxLength}
													...
												{/if}
											{:else}{/if}
										</div>
									{/if}
								</span>
							{/each}
						</div>
					</div>
				{/if}
			{/if}
		</div>
	{/if}

	{#if errorMessage && error}
		<span class="bbInputErr db w100 text-danger fs80 or2 lh-sm">{errorMessage}</span>
		<!-- FORCES or2 order 2 // mobile app AC modal appends input back on acMobileModalComponent close, this keeps displayed elements in correct order-->
	{/if}
</div>

{#if !$device.desktop}
	<svelte:component
		this={acMobileModalComponent}
		bind:open={acMobileModalOpen}
		kind="crystal"
		message
		singleAction={false}
		mobileBarTitle="Who are you paying?"
		disabledAction
		hideCloseButton
		on:close={closeACMobileModal}
		contentClass="bg-none shadow-none m0 py-3 px-3 flex-1"
		footClass="dn-i"
		onMountURLParameter={{ ac: 1 }}
		onDestroyURLParameter={{ ac: 1 }}
	>
		<div id="ACModW" bind:this={acModalPlaceholder} />
	</svelte:component>
{/if}

<style>
	:global(.container__footer > button.button-today) {
		background-color: var(--bg-primary) !important;
		color: var(--bg-primary-text) !important;
		padding: 3px 7px 4px;
		border-radius: 3px;
		margin-right: 10px;
	}

	:global(.month-item-header > div > select) {
		padding: 7px 10px !important;
		border: 1px solid var(--border-color);
		border-radius: var(--border-radius);
		cursor: pointer;
	}
	:global(.month-item-header > div > select option) {
		font-size: 13px !important;
	}

	:global(input.form-control.xxl) {
		border: none !important;
		border-bottom: 2px solid var(--border-color) !important;
		font-size: 33px;
		line-height: 1.5em;
		font-weight: 600;
		text-align: center;
		border-radius: 0 !important;
		height: 60px;
		font-style: normal !important;
	}

	:global(input.form-control.xxl::placeholder) {
		font-weight: 400 !important;
		color: var(--text-muted-light);
	}

	:global(input.form-control.line) {
		border: none !important;
		border-bottom: 1px solid var(--border-color) !important;
		border-radius: 0 !important;
		padding: 1px;
	}

	/* autocomplete feature */
	.bbInput.isAC {
		position: relative;
	}
	.bbInput_ac {
		left: 0;
		top: calc(100% + 2px);
		z-index: 4;
		background: var(--bg-white);
	}

	.bbInput_icon {
		left: 10px;
	}
	.bbInput_iconAction {
		right: 10px;
		transition: 0.5s ease;
		cursor: pointer;
	}
	.bbInput_iconAction:hover {
		opacity: 0.8;
	}
	.bbInput_withActionIcon {
		padding-right: 28px !important;
	}

	.gs_cm_ac_lbl {
		display: block;
		width: 100%;
		padding: 10px 15px;
		font-size: 14px;
		line-height: 14px;
		text-decoration: none !important;
		user-select: none !important;
		-webkit-user-select: none !important;
		-webkit-user-select: none !important;
		-moz-user-select: none !important;
		-ms-user-select: none !important;
	}

	input.loading {
		opacity: 0.9;
		cursor: not-allowed;
		pointer-events: none;
		filter: grayscale(1);
		position: relative;
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.bbInput_ac {
			right: 0;
			left: 0;
			top: calc(100% + 2px);
			position: absolute !important;
			width: 100%;
			min-width: 200px;
			max-height: 300px;
			box-shadow: 0 9px 26px rgba(7, 17, 51, 0.12);
			user-select: none;
			overflow: hidden !important;
			padding: 0;
		}

		.bbInput_ac_i {
			padding: 15px 0;
		}

		.gs_cm_item:hover {
			background: var(--bg-whitesmoke);
		}
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 992px) {
		:global(input.form-control.xxl) {
			font-size: 25px;
		}
		:global(input.form-control.xxl::placeholder) {
			font-size: 22px;
		}

		/* AUTOCOMPLETE MODAL */
		.isACMobile #ACModW .form-control {
			box-shadow: var(--shadow-popup);
		}
		.bbInput_ac {
			bottom: auto !important;
			top: auto !important;
			position: relative !important;
		}
	}
</style>
