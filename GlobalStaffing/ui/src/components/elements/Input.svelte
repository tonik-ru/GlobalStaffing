<svelte:options accessors />

<!--
    BBA Input
    Developer: Nejc Fleimisch Bezlaj, Kawsar Ahmed
    Example of use:
        <Input bind:value={propName} label="Phone" />
        <Input bind:value={propName} type="email" required label="Email Address" />

-->
<script lang="ts">
	import { accountLocale } from '../../services/utilities/stores';
	import _ from '../../services/utilities/languages';
	import { afterUpdate, beforeUpdate, onDestroy, onMount, createEventDispatcher, tick } from 'svelte';
	import { Regex } from '../../services/utilities/regex';
	import { Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';

	/* Element options */
	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbInput-' + randomN;
	export let name = 'bbInput-' + randomN;
	export let type: string = 'text';
	export let value: any = null;
	export let valueUnmasked: any = null;
	export let label = '';
	export let size: string = 'lg'; //lg // xl // xxl will change the style to big borderless number input style
	export let className: string = '';
	export let componentClass: string = '';
	export let placeholder: string = '';
	export let format: string = ''; // supported: "currency"
	export let decimals = undefined;
	export let selectAll = undefined;
	export let onInput = undefined;
	export let onKeyPress = undefined;
	export let onKeyUp = undefined;
	export let onKeyDown = undefined;
	export let required = undefined; // checks if exist or "silent", "ignorePattern" // silent example: used in password field where user is entering  existing password and required message shouldn't show them password characters limitation error
	export let rejectPattern: RegExp = undefined;
	export let pattern = undefined;
	export let hideErrorMessage = undefined;
	export let min = undefined; // will be used for min number, min date (for expiration date fields)
	export let max = undefined; // will be used for max number, max date (for expiration date fields)
	export let autoFocus = false;
	export let nativeAutocomplete = true;
	export let disabled = false;
	export let maxYear: number = 0;
	export let autoComplete = []; // array to search for auto complete
	export let acSelect = undefined;
	export let acConstructor = '';
	let acResults = [];
	let acTextKey = 'text';

	// export let rejectPattern = undefined;
	/* End element options */

	let ref = undefined;
	let acRef = undefined;
	let error = false;
	let errorMessage;
	let prevFormat = '';
	let rejectPatternMatch = false;
	let prevValue: any = null;
	let prevValueUnmasked: any = null;
	let prevAutoComplete = [];
	const dispatch = createEventDispatcher();

	if (disabled) required = false;

	let isPasswordConfirmInput = false;
	let passwordInput = undefined; //password input before/next to password confirm input, used to compare the value if matches
	/* SET TYPE */
	const setType = (node) => {
		node.type = type;
		if (type == 'pin') {
			node.type = 'password';
		}

		if (type == 'password-confirm') {
			isPasswordConfirmInput = true;
			node.type = 'password';
			type = 'password';
		}
	};

	// checks on cycle update if component was in error state (cases where binded to data object updates it runs a new cycle on all binded components)
	let hadErrorState = false;
	beforeUpdate(() => {
		if (ref && ref.classList.contains('error')) {
			hadErrorState = true;
		}
		if (value && typeof value == 'string' && (value.includes('  ') || (pattern && !value.match(pattern)))) {
			hadErrorState = true;
		}
	});
	afterUpdate(async () => {
		// console.log('updated input');
		prevValue = value;
		prevValueUnmasked = valueUnmasked;

		if (hadErrorState) {
			hadErrorState = errorHandler();
		}
		checkFormatDate(false);
	});

	let isDate = false;
	const checkFormatDate = (importing) => {
		/* DATE TYPE - IMPORT CALENDAR */
		if (type == 'date' || (ref && ref.getAttribute('aria-current') == 'date') || isDate) {
			isDate = true;
			type = 'text'; // resets to text because if date type, browser will force its own calendar component
			if (value && !value.startsWith('000')) {
				value = new Date(value).toLocaleDateString('en-US', {
					year: 'numeric',
					month: '2-digit',
					day: '2-digit',
				});
			} else if (value && value.startsWith('000')) {
				value = '';
			}

			if (importing) {
				import('litepicker').then((res) => {
					import('litepicker/dist/plugins/mobilefriendly');
					let litepicker = res.default;
					let _startDate = value;
					let _today = new Date();
					let currentYear = _today.getFullYear();
					let _maxYear = currentYear + maxYear,
						_minYear = currentYear - 100;

					if (_startDate && !_startDate.startsWith('000') && _maxYear < currentYear) {
						_startDate = _today.getMonth() + 1 + '/' + _today.getDate() + '/' + _maxYear;
					}
					new litepicker({
						element: document.querySelector('#' + id),
						format: 'MM/DD/YYYY',
						plugins: ['mobilefriendly'],
						startDate: _startDate ? (_startDate ? _startDate : _today) : '',
						allowRepick: true,
						dropdowns: {
							minYear: _minYear,
							maxYear: _maxYear,
							years: true,
							months: true,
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

								let event_input = new Event('input');
								ref.dispatchEvent(event_input);
							});
						},
					});
				});
			}
		} else if (type == 'daterange' || (ref && ref.getAttribute('aria-current') == 'date') || isDate) {
			isDate = true;
			type = 'text';
			if (value && !value.startsWith('000')) {
				value = new Date(value).toLocaleDateString('en-US', {
					year: 'numeric',
					month: '2-digit',
					day: '2-digit',
				});
			} else if (value && value.startsWith('000')) {
				value = '';
			}
		}
	};
	checkFormatDate(true);

	let focusTmr;
	onMount(async () => {
		handleFormat();

		if (!value && valueUnmasked) value = valueUnmasked;

		if (autoFocus && ref) {
			clearTimeout(focusTmr);
			focusTmr = setTimeout(() => {
				if (ref) {
					ref.focus({ preventScroll: true });
				}
			}, 300);
		}

		if (ref) {
			let passFields = ref.parentElement.parentElement.parentElement.querySelectorAll("input[type='password']");
			passwordInput = passFields[passFields.length - 2]; // takes length - 1 field (2 in count) because sometimes there can be 3 password fields (old,new,confirm). Validate logic also checks the same
		}

		// if (autoComplete.length > 0) {
		// 	initAutoComplete();
		// }
	});

	const handleFormat = async () => {
		if (format != '') {
			let t_format = format;
			if (prevFormat == t_format) return;
			prevFormat = t_format;
			await import('../../services/utilities/format').then((res) => {
				if (t_format == 'currency' || t_format.toLowerCase().startsWith('currency-')) {
					if (t_format.toLowerCase() == 'currency') {
						if (ref.dataset.imask) {
							const event = new CustomEvent('IMASKUpdate', { detail: { format: t_format, decimals: decimals } });
							ref.dispatchEvent(event);
						} else {
							new res.default().Currency(ref, decimals);
							//if (valueUnmasked && !value) {
							// if (value && valueUnmasked) {
							// 	// value = FormatString.Currency(valueUnmasked);
							// }
						}
					} else if (t_format.toLowerCase().startsWith('currency-')) {
						if (ref.dataset.imask) {
							const event = new CustomEvent('IMASKUpdate', { detail: { format: t_format, decimals: decimals } });
							ref.dispatchEvent(event);
						} else {
							new res.default().Currency(ref, t_format);
							//if (valueUnmasked && !value) {
							// if (value) {
							// 	value = FormatString.Currency(valueUnmasked, t_format);
							// }
						}
					}
				}
			});
			ref.addEventListener('IMASK_UPDATED_UPDATEREF', (event) => {
				formatFix();
				bindUnmasked();
			});
		}
	};

	//format changes ... example currency change
	$: if (format != '') {
		setTimeout(async () => {
			await handleFormat();
		}, 30);
	}

	$: if (valueUnmasked !== prevValueUnmasked) {
		if (value === prevValue && prevValueUnmasked !== valueUnmasked && valueUnmasked === '') {
			console.log('updating input from new unmasked bind');
			value = valueUnmasked;
		}
	}

	$: if (autoComplete.length) {
		initAutoComplete();
	}

	onDestroy(() => {
		//value = "";
		//if (tinyDatePicker!=null) tinyDatePicker.destroy();
	});

	/* HIGHLIGHT ON INPUT FOCUS OPTION */
	let highlightOnFocus = undefined;
	if (selectAll != undefined && value != '') {
		highlightOnFocus = () => {
			ref.select();
		};
	}

	let fixTmr;
	let time = 50;
	let errorOnBlur = undefined;
	if (required && (required != 'silent' || rejectPattern)) {
		errorOnBlur = () => {
			if (type == 'data' || (ref != null && ref.getAttribute('aria-current') == 'date')) {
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
	}

	const handleRejectPatternError = () => {
		dispatch('rejectPattern');
	};

	const errorHandler = () => {
		if (!value && !rejectPattern && required != 'silent' && required != 'ignorePattern') {
			error = true;
		} else if (typeof value === 'string' && value.includes('  ')) {
			// preventing multiple spaces in input
			ref.setAttribute('maxlength', ref.value.length - 1);
			error = true;
			errorMessage = 'Multiple spaces are not allowed';
		} else if (pattern && !value.match(pattern)) {
			error = true;
		} else if (type == 'email') {
			error = !Regex.Email().test(value);
		} else if (type == 'pin') {
			error = !Regex.Pin().test(value);
		} else if (type == 'password') {
			if (required == 'ignorePattern') {
				if (!value) {
					error = true;
				} else {
					error = false;
				}
			} else {
				if (!isPasswordConfirmInput) {
					error = !Regex.Password().test(value);
					if (error) {
						if (!hideErrorMessage) {
							errorMessage = _.GetError('strongPassword');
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
			let mDate = max ? new Date(max).getTime() : new Date(min).getTime();

			if (max) {
				error = vDate > mDate ? true : false;
			} else {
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
				ref.setAttribute('maxlength', null);
			}
		}

		return error;
	};

	function formatFix() {
		if (!ref) return;
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			if (!ref) return;
			value = ref.value;
		}, 300);
	}

	let unmaskTmr;
	const bindUnmasked = () => {
		if (!ref) return;
		clearTimeout(unmaskTmr);
		unmaskTmr = setTimeout(() => {
			if (!ref) return;
			valueUnmasked = ref.getAttribute('value-nomask');
		}, 10);
	};

	const handleDateInputKeyPress = (node) => {
		node.stopPropagation();
		node.preventDefault();
	};

	const handleKepUp = (node) => {
		if (!node) return;

		if (!onKeyUp && !onKeyDown && !onKeyPress) {
			if (node.key == 'Enter') {
				node.stopPropagation();
				node.preventDefault();
			}
		}

		if (autoComplete.length > 0 && value !== '') {
			acResults = autoComplete;
			if (acResults.length > 0) {
			}
		} else {
			acResults = [];
		}
	};

	const handlePassTyping = () => {
		clearTimeout(fixTmr);
		fixTmr = setTimeout(() => {
			if (!isPasswordConfirmInput) {
				error = !Regex.Password().test(value);
				if (error) {
					errorMessage = _.GetError('strongPassword');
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
			error = !Regex.Pin().test(value);
			if (error) {
				errorMessage = 'Pin should be min 4 and max 6 digits of Numbers Only';
			}
		}, 300);
	};

	const handleAutoCompleteSelect = (selectedValue) => {
		if (!selectedValue) return;

		acSelect = selectedValue;
		acResults = [];
		value = '';
		dispatch('select', { selectedValue });
	};

	const initAutoComplete = () => {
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
					// case 'value':
					// 	itemValueKey = cRepl;
					// 	if (items.length > 0 && items[0][itemValueKey] == undefined) {
					// 		itemValueKey = 'value';
					// 	}
					// 	break;
				}
			}
		}
	};
</script>

<div class="bbInput {className != '' ? ' ' + className : ''}" class:isAC={autoComplete.length > 0}>
	{#if label != ''}
		<Label text={label} />
	{/if}

	<!-- bind:this="{ref}" -->
	<input
		{id}
		name={id != '' && !id.startsWith('bbInput') && name.startsWith('bbInput') ? id : name}
		use:setType
		on:focus={highlightOnFocus || undefined}
		on:blur={errorOnBlur || undefined}
		class="form-control{componentClass != '' ? ' ' + componentClass : ''} {size}"
		class:error
		class:t-i={placeholder && !value}
		bind:this={ref}
		bind:value
		on:input={format != '' && ref != null ? formatFix : undefined}
		on:input={(format == 'currency' || format.startsWith('currency')) && ref ? bindUnmasked : undefined}
		on:input={(type == 'password' || type == 'password-confirm') && required && required != 'silent' && required != 'ignorePattern' ? handlePassTyping : undefined}
		on:input={type == 'pin' && required && required != 'silent' ? handlePinTyping : undefined}
		on:input={onInput || undefined}
		on:keypress={isDate ? (node) => handleDateInputKeyPress(node) : undefined || undefined}
		on:keypress={onKeyPress || undefined}
		on:keyup={autoComplete.length > 0 ? (node) => handleKepUp(node) : undefined || undefined}
		on:keyup={onKeyUp || undefined}
		on:keydown={onKeyDown || undefined}
		disabled={disabled || undefined}
		{placeholder}
		{pattern}
		aria-disabled={disabled || undefined}
		aria-current={isDate ? 'date' : undefined}
		aria-required={required}
		aria-valuemax={max || undefined}
		aria-valuemin={max || undefined}
		aria-invalid={rejectPatternMatch || undefined}
		autocomplete={!nativeAutocomplete || autoComplete.length > 0 ? `off` : undefined}
		{...$$restProps} />
	{#if errorMessage && error}
		<span class="db w100 text-danger fs80">{errorMessage}</span>
	{/if}

	{#if autoComplete.length > 0 && acResults.length > 0}
		<div bind:this={acRef} class="bbInput_ac gs_cmw minW100">
			{#each acResults as acItem}
				<span class="gs_cm_item wfc minW100 d-flex gap-2 flex-row justify-content-start align-items-center" on:click={() => handleAutoCompleteSelect(acItem)}>
					{#if acConstructor}
						{acItem[acTextKey]}
					{:else}
						{acItem}
					{/if}
				</span>
			{/each}
		</div>
	{/if}
</div>

<style>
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
	}

	:global(input.form-control.xxl::placeholder) {
		font-weight: 400 !important;
		color: var(--text-muted-light);
	}

	/* autocomplete feature */
	.bbInput.isAC {
		position: relative;
	}
	.bbInput_ac.gs_cmw {
		display: block !important;
		left: 0;
		top: calc(100% + 2px);
	}
</style>
