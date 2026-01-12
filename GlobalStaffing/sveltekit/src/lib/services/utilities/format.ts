import { get } from 'svelte/store';
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';
import 'imask/esm/masked/dynamic';
import 'imask/esm/masked/pattern';
import { accountLocale, publicTokens } from './stores';
import type { InputMask } from 'imask/esm/index';
import Storage from './storage';
import { dateConvertToUTC } from './dates';

const storage = new Storage();
const displayBalances = storage.getCookie('displayBalances') === '0' ? false : true;

declare global {
	interface Window {
		clipboardData?: any;
	}
}

export const truncate = (fullStr: string, strLen = 15, separator = '...') => {
	if (!fullStr || fullStr.length <= strLen) return fullStr;

	const sepLen = separator.length,
		charsToShow = strLen - sepLen,
		frontChars = Math.ceil(charsToShow / 2),
		backChars = Math.floor(charsToShow / 2);

	return fullStr.substr(0, frontChars) + separator + fullStr.substr(fullStr.length - backChars);
};

export const shorten = (fullStr: string, strLen = 15, reverse = false) => {
	if (!fullStr || fullStr.length <= strLen) return fullStr;
	if (reverse) {
		return fullStr.substr(fullStr.length - strLen);
	} else {
		return fullStr.substr(0, strLen);
	}
};

export const capitalize = (word) => {
	return word.charAt(0).toUpperCase() + word.slice(1);
};

export const isStableCoin = (currency: string) => {
	let _isStableCoin = false;
	if (currency.indexOf('-') > -1) {
		currency = currency.split('-')[1];
	}
	if (currency.toLowerCase().includes('usd') || currency.toLowerCase().includes('eur')) {
		_isStableCoin = true;
	}
	return _isStableCoin;
};

const handleForceCurrency = (currency: string, forceCrypto: boolean) => {
	const c = currency.split('-')[currency.toLowerCase().startsWith('currency') ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network)
	if (c && (forceCrypto || !isStableCoin(currency))) {
		return 'x ' + c; // x ETH, x BTC...
	} else {
		return undefined;
	}
};

const getCoinDecimalLength = (currency?: string, input = false) => {
	const minDecimal = input ? 8 : 2;
	if (!currency) return minDecimal;
	const c = currency.split('-')[currency.toLowerCase().startsWith('currency') ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network
	const isStable = isStableCoin(c);
	const _publicTokens = get(publicTokens);
	if (isStable) {
		return 2;
	}
	if (!_publicTokens?.length) {
		return isStable && !input ? 2 : 8;
	}
	const filterredPT = _publicTokens.filter((pt: iCryptoCoinView1) => pt.coinCode == c);
	if (filterredPT.length > 0) {
		return filterredPT[0].decimals;
	} else {
		return isStable && !input ? 2 : 8;
	}
};

const handleLocalizeDecimal = (value: string) => {
	const accLocale = get(accountLocale);
	const localeDecimalSeparator = accLocale?.decimals ?? '.';
	// figure out if the value has a decimal separator and if it's the last non number character
	// then remove all non number characters and place in the correct decimal separator
	if (value == null) return '';
	let str = String(value).trim();

	// preserve sign if present
	const isNegative = /^\s*-/.test(str);

	// keep only digits and separators ('.' and ',')
	str = str.replace(/[^0-9.,]+/g, '');

	if (!str) return '';

	// positions and counts
	const lastDot = str.lastIndexOf('.');
	const lastComma = str.lastIndexOf(',');
	const dotCount = (str.match(/\./g) || []).length;
	const commaCount = (str.match(/,/g) || []).length;

	const lastSepIndex = Math.max(lastDot, lastComma);
	const hasDot = lastDot !== -1;
	const hasComma = lastComma !== -1;

	// digits only version (no separators)
	const digitsOnly = str.replace(/[.,]/g, '');

	// If there is no separator, return digits only
	if (lastSepIndex === -1) {
		return (isNegative ? '-' : '') + digitsOnly;
	}

	// Helper to rebuild with decimal at given index
	const buildWithDecimalAt = (index: number) => {
		const before = str.slice(0, index);
		const after = str.slice(index + 1);
		const beforeDigits = before.replace(/[.,]/g, '');
		const afterDigits = after.replace(/[.,]/g, '');
		if (afterDigits.length === 0) {
			return (isNegative ? '-' : '') + (beforeDigits + afterDigits);
		}
		return (isNegative ? '-' : '') + beforeDigits + localeDecimalSeparator + afterDigits;
	};

	// If both separators exist, treat the rightmost one as decimal separator
	if (hasDot && hasComma) {
		return buildWithDecimalAt(lastSepIndex);
	}

	// Only one type of separator exists
	const sepCount = hasDot ? dotCount : commaCount;
	const digitsAfter = str.length - lastSepIndex - 1;

	// If more than one occurrence of the same separator, assume thousands grouping only
	if (sepCount > 1) {
		return (isNegative ? '-' : '') + digitsOnly;
	}

	// Single separator: decide if decimal or thousands
	// Heuristic:
	// - if there are no digits after -> treat as thousands (remove)
	// - if digitsAfter == 3 -> likely thousands grouping -> remove
	// - otherwise -> treat as decimal
	if (digitsAfter === 0 || digitsAfter === 3) {
		return (isNegative ? '-' : '') + digitsOnly;
	}

	return buildWithDecimalAt(lastSepIndex);
};

export default class Format {
	accLocale = get(accountLocale);
	Currency(inputElement: any, format?: '' | String | 'currency' | '%' | 'int%', input = false) {
		// format as string = currency, format as number = decimals
		const ref = inputElement;
		if (!ref) return;
		let setNew = true;
		if (ref && ref.dataset && ref.dataset.imask) {
			setNew = false;
		}
		const strippedRefValue = number(ref.value);
		const formattedRefValue = this.formattedNumber(strippedRefValue);
		ref.value = ref.value ? formattedRefValue : ref.value;

		ref.dataset.imask = true;
		const maskOptions = imaskCurrencyFormat(ref, format, input);

		let mask: InputMask = {} as InputMask;
		if (setNew) {
			mask = IMask(ref, maskOptions);
		} else {
			mask.updateValue();
		}

		if (!ref.dataset.lp) {
			ref.addEventListener('paste', (event: any) => {
				event.preventDefault();
				const clipboardData = event.clipboardData || window['clipboardData'];
				let pastedData = clipboardData.getData('Text');
				pastedData = handleLocalizeDecimal(pastedData);
				const stripped: number = number(pastedData);
				if (typeof stripped == 'number' && stripped) {
					ref.value = stripped;
					mask.value = this.formattedNumber(stripped);
				}
			});
			ref.dataset.lp = true;
		}

		if (!ref.dataset.lmu) {
			ref.addEventListener('IMASKUpdate', (event: any) => {
				const { format, update, clear, input } = event.detail;
				let amount = event.detail.amount ? number(event.detail.amount) : undefined;
				if (!amount && ref) {
					amount = number(ref.value);
				}
				if (mask) {
					if (clear) {
						mask.value = '';
						ref.value = '';
						ref.removeAttribute('value-nomask');
					}

					if (!clear && amount) {
						let amountFormatted = this.formattedNumber(amount);
						mask.value = amountFormatted;
					}
				}
				if (format && update && mask) {
					const maskOptions = imaskCurrencyFormat(ref, format, input);
					mask.updateOptions(maskOptions);
				}
			});
		}
		ref.dataset.lmu = true;

		mask.on('complete', function () {
			if (ref) {
				ref.setAttribute('value-nomask', mask._unmaskedValue);
				const event = new CustomEvent('IMASK_UPDATED_UPDATEREF');
				ref.dispatchEvent(event);
			}
		});

		mask.on('accept', () => {});

		return mask;
	}

	formattedNumber = (number: Number) => {
		let formattedNumber: string = String(number);
		if (!this.accLocale) return formattedNumber;

		if (formattedNumber.includes(this.accLocale.thousands) && formattedNumber.includes(this.accLocale.decimals)) {
			if (this.accLocale.thousands === '.') {
				formattedNumber = formattedNumber.replaceAll('.', '');
				formattedNumber = formattedNumber.replaceAll(',', '.');
			} else if (this.accLocale.thousands === ',') {
				formattedNumber = formattedNumber.replaceAll(',', '');
			} else if (this.accLocale.thousands === ' ') {
				formattedNumber = formattedNumber.replaceAll(' ', '');
				formattedNumber = formattedNumber.replaceAll(',', '.');
			}
		} else {
			formattedNumber = formattedNumber.replaceAll(',', this.accLocale.decimals).replaceAll('.', this.accLocale.decimals);
		}
		return formattedNumber;
	};
}

const handleSpecialCases = (ref: any, format?: '' | String | 'currency' | '%' | 'int%') => {
	return { ref, format };
};

const imaskCurrencyFormat = (ref: any, format?: '' | String | 'currency' | '%' | 'int%', input = false) => {
	const minDecimal = input ? 8 : 2;
	const accLocale = get(accountLocale);
	let forcedCurrency = '';
	let isStable = true;
	let peggedCurrencyFormat = '$x';
	if (String(format).toLowerCase().includes('eur')) {
		peggedCurrencyFormat = 'x€';
	}
	if (format && typeof format == 'string') {
		forcedCurrency = handleForceCurrency(format, false) || '';
		isStable = isStableCoin(format);
	}

	const sc = handleSpecialCases(ref, format);
	ref = sc.ref;
	if (format) {
		format = sc.format;
	}

	const formatSet = forcedCurrency ? forcedCurrency : peggedCurrencyFormat;
	const decimal = accLocale?.decimals ? accLocale.decimals : '.';
	const thousandsSep = accLocale?.thousands ? accLocale.thousands : ',';
	if (ref != undefined && ref.value != undefined && ref.value.indexOf(formatSet.split('x')[0]) > -1) {
		if (thousandsSep === '.') {
			ref.value = ref.value.replace(formatSet.split('x')[0], '').replace(/./g, '');
		} else if (thousandsSep === ',') {
			ref.value = ref.value.replace(formatSet.split('x')[0], '').replace(/,/g, '');
		} else if (thousandsSep === ' ') {
			ref.value = ref.value.replace(formatSet.split('x')[0], '').replace(/ /g, '');
		}
	}

	const decimals = typeof format == 'number' ? format : isStable ? minDecimal : 8;
	const maskOptions = {
		mask: [
			{ mask: '' },
			{
				mask: formatSet,
				prepare: function (str: string, event: any) {
					if (ref.dataset.prepare) {
						str = str.replace(thousandsSep, '');
						return str;
					} else {
						return str;
					}
				},
				lazy: false,
				blocks: {
					x: {
						mask: Number,
						scale: decimals, // digits after point, 0 for integers
						signed: false, // disallow negative
						thousandsSeparator: thousandsSep, // any single char
						padFractionalZeros: false, // if true, then pads zeros at end to the length of scale
						normalizeZeros: true, // appends or removes zeros at ends
						radix: decimal == '.' ? '.' : ',', // fractional delimiter
						mapToRadix: [',', '.'] // symbols to process as radix
					}
				}
			}
		]
	};

	return maskOptions;
};

interface iCurrencyConfig {
	currency?: string;
	isInput?: boolean;
	forceCrypto?: boolean;
	showCurrency?: boolean;
	maxDecimals?: number;
	minDecimals?: number;
	approximate?: boolean;
}

export class FormatString {
	static Currency(string: any, config: iCurrencyConfig = {}) {
		if (config.currency === undefined) config.currency = '';
		if (config.isInput === undefined) config.isInput = false;
		if (config.forceCrypto === undefined) config.forceCrypto = false;
		if (config.showCurrency === undefined) config.showCurrency = true;
		const minDecimal = config.isInput ? 8 : (config.minDecimals ?? 2);
		if (string == undefined || string == null) return '';
		const accLocale = get(accountLocale);
		let forcedCurrency = '';
		let isStable = true;
		let isUSDStable = config.currency.toLowerCase().startsWith('usd') || config.currency.toLowerCase().endsWith('usd');
		let isEURStable = config.currency.toLowerCase().startsWith('eur') || config.currency.toLowerCase().endsWith('eur');
		if (isEURStable) {
			config.forceCrypto = true;
		}
		if (config.currency) {
			forcedCurrency = handleForceCurrency(config.currency, config.forceCrypto) || '';
			isStable = config.forceCrypto ? false : isStableCoin(config.currency);
		}

		const format = forcedCurrency ? forcedCurrency : accLocale?.currencyFormat ? accLocale.currencyFormat : '$x';
		const locale = accLocale?.locale ? accLocale.locale : 'en-US';
		const decimal = accLocale?.decimals ? accLocale.decimals : '.';
		let getCoinDecimals = getCoinDecimalLength(config.currency);
		if (config.maxDecimals && getCoinDecimals > config.maxDecimals) {
			getCoinDecimals = config.maxDecimals;
		}
		if (minDecimal > getCoinDecimals) {
			getCoinDecimals = minDecimal;
		}
		const useMinDecimal = config.minDecimals !== undefined || isStable || !config.currency;
		string = string.toLocaleString(locale, { minimumFractionDigits: useMinDecimal ? minDecimal : 0, maximumFractionDigits: getCoinDecimals });
		let negative = false;
		if (string.startsWith('-')) {
			negative = true;
			string = string.substring(1);
		}

		if (config.showCurrency && format && format.indexOf('x') > -1) {
			string = format.replace('x', string);
		}

		if (negative) {
			string = '-' + string;
		}

		if (!displayBalances) {
			string = '*****';
		}

		//if decimal are all 0, remove them regex
		string = string.replace(/\.0+$/, '.00');

		if (config.approximate) {
			string = '≈' + string;
		}
		return string;
	}

	static CurrencyShort(string: any, config: iCurrencyConfig = {}) {
		// Parse the numeric value first before formatting
		const numericValue = parseFloat(string) || 0;

		// Apply short formatting based on numeric value
		let shortValue: string;
		if (numericValue >= 1000000000000) {
			shortValue = (numericValue / 1000000000000).toFixed(2);
			if (shortValue.endsWith('.00')) {
				shortValue = shortValue.slice(0, -3);
			}
			shortValue = shortValue + 'T';
		} else if (numericValue >= 1000000000) {
			shortValue = (numericValue / 1000000000).toFixed(2);
			if (shortValue.endsWith('.00')) {
				shortValue = shortValue.slice(0, -3);
			}
			shortValue = shortValue + 'B';
		} else if (numericValue >= 1000000) {
			shortValue = (numericValue / 1000000).toFixed(2);
			if (shortValue.endsWith('.00')) {
				shortValue = shortValue.slice(0, -3);
			}
			shortValue = shortValue + 'M';
		} else if (numericValue >= 1000) {
			shortValue = (numericValue / 1000).toFixed(2);
			if (shortValue.endsWith('.00')) {
				shortValue = shortValue.slice(0, -3);
			}
			shortValue = shortValue + 'K';
		} else {
			// For values less than 1M, use the regular Currency formatting
			return this.Currency(string, config);
		}

		// Apply currency formatting to the shortened value
		return this.Currency(shortValue, { ...config, showCurrency: config.showCurrency });
	}

	static Date(string: Date | string | undefined, withTime = false) {
		const accLocale = get(accountLocale);
		const locale = accLocale?.locale;
		// string = new Date(string).toLocaleDateString(locale);
		if (string) {
			string = new Date(string).toLocaleDateString('en-US');
			if (withTime) {
				string = new Date(string).toLocaleString('en-US');
			}
		}
		return string;
	}

	static DateWithTime(string: Date | string | undefined, timeNewLine = false) {
		const accLocale = get(accountLocale);
		const locale = accLocale?.locale;
		if (string) {
			string = new Date(string).toLocaleDateString('en-US', { hour: 'numeric', minute: 'numeric', hour12: true });
			if (timeNewLine) {
				string = string.replace(' ', '').replace(',', '<br/>'); // requires {@html string} svelte mode!
			}
		}
		return string;
	}

	static Percentage(value: number, decimals = 2) {
		if (typeof value !== 'number') {
			value = number(value) || 0;
		}
		let str = value ? value.toFixed(decimals) : '0.00';
		if (str.endsWith('.00')) {
			str = str.slice(0, -3);
		}
		return str + '%';
	}

	static Number(string: number, decimalLength?: number) {
		try {
			if (!isFinite(string) || isNaN(string)) return '0';

			const accLocale = get(accountLocale);
			const locale = accLocale?.locale;
			const len = Math.min(20, Math.max(0, Math.floor(decimalLength ?? 2)));
			const minLen = Math.min(len, 2);
			let r = string.toLocaleString(locale, { minimumFractionDigits: minLen, maximumFractionDigits: len });
			if (r.endsWith('.00')) {
				r = r.slice(0, -3);
			}
			return r;
		} catch {
			return String(string);
		}
	}

	static Energy(value: number, decimalLength: number = 2, inputPresentation?: PoolAllPackagesUnit) {
		const units = ['Wh', 'kWh', 'MWh', 'GWh', 'TWh', 'PWh'];
		const startIndex = inputPresentation ? { K: 1, M: 2, G: 3, T: 4, P: 5 }[inputPresentation] || 0 : 0;

		let unitIndex = startIndex;

		while (value >= 1000 && unitIndex < units.length - 1) {
			value /= 1000;
			unitIndex++;
		}

		return this.Number(value, decimalLength) + ' ' + units[unitIndex];
	}

	static NumberToHashrate(number: number, numberHashPresentation?: PoolAllPackagesUnit, decimalLength?: number) {
		const units = ['H/s', 'KH/s', 'MH/s', 'GH/s', 'TH/s', 'PH/s'];
		const startIndex = numberHashPresentation ? { K: 1, M: 2, G: 3, T: 4, P: 5 }[numberHashPresentation] || 0 : 0;

		let unitIndex = startIndex;
		let value = number;

		while (value >= 1000 && unitIndex < units.length - 1) {
			value /= 1000;
			unitIndex++;
		}

		return this.Number(value, decimalLength) + ' ' + units[unitIndex];
	}
}

export class Unformat {
	static GetRawNumber(string: string) {
		return (string = string.replace(/[^0-9.]/g, ''));
	}
	static Currency(string: string) {
		const accLocale = get(accountLocale);
		if (string != null && string != '' && typeof string != 'number') {
			const decimal = accLocale?.decimals ? accLocale.decimals : '.';
			const format = accLocale?.currencyFormat ? accLocale.currencyFormat : '$x';
			string = string.replace(format.split('x')[0], '');
			if (decimal == ',') {
				string = string.replace(/./g, '');
			} else {
				string = string.replace(/,/g, '');
			}
			if (string.endsWith('.') || string.endsWith(',')) string = string.slice(0, -1);
		}
		return string;
	}
	static Date(string: string | number | Date) {
		const ticks = Number(dateConvertToUTC(string));
		if (ticks) string = ticks;
		return string;
	}
}

export const fixRounding = (number: number, precision: number) => {
	const power = Math.pow(10, precision || 0);
	return Math.round(number * power) / power;
};

export const round = (number: number, decimal: number) => {
	return Number(fixRounding(number, decimal));
};

export const number = (value: string | number): number => {
	const accLocale = get(accountLocale);
	if (!accLocale) return Number(value);

	if (typeof value === 'number') {
		return value;
	} else if (!value) {
		return 0;
	}

	value = value.replace(/^(-)|[^0-9.,]+/g, '$1'); // remove any non digit characters
	const valueFormatted = value.includes(',') && (value.includes('.') || value.includes(' ')) ? true : false;
	const receivedFormat = value.replace(/^(-)|[^ .,]+/g, '$1');
	// Replace common thousands separators with an empty string

	let normalizedString = '';

	if (valueFormatted && receivedFormat.endsWith('.,')) {
		normalizedString = value.replace(/[. ]+/g, '');
	} else if (valueFormatted) {
		normalizedString = value.replace(/[, ]+/g, '');
	} else {
		if (!valueFormatted && value.includes(accLocale.thousands) && Number(value) > 999) {
			normalizedString = value.replaceAll(accLocale.thousands, '');
		} else {
			normalizedString = value.replaceAll(',', '.');
		}
	}

	// Replace other decimal separators with a dot
	normalizedString = normalizedString.replace(/,/g, '.');

	// Convert to a number
	const num = Number(normalizedString);

	// Check if the conversion result is a valid number
	return isNaN(num) ? 0 : num;
};

export const numberPrepForUI = (value: number): string => {
	const accLocale = get(accountLocale);
	let valString = String(value);
	if (!accLocale) return valString;
	if (valString.includes('.')) {
		valString = valString.replace('.', accLocale.decimals);
	}
	return valString;
};

export const msToTime = (ms) => {
	ms = Math.abs(ms);
	let seconds: number = Number((ms / 1000).toFixed(1));
	let minutes: number = Number((ms / (1000 * 60)).toFixed(1));
	let hours: number = Number((ms / (1000 * 60 * 60)).toFixed(1));
	let days: number = Number((ms / (1000 * 60 * 60 * 24)).toFixed(1));
	if (seconds < 60) return seconds + ' Sec';
	else if (minutes < 60) return minutes + ' Min';
	else if (hours < 24) return hours + ' Hrs';
	else return days + ' Days';
};

export const ticksToTime = (ticks) => {
	return msToTime(ticks / 10000);
};

export const cryptoAddressValidator = (address: string, coinCode: string, network: string) => {
	// KDA remove last :x (blockchain indicator which is needed for server to work properly but frontend must hide it)
	if (coinCode === 'KDA') {
		address = address.replace(/:\d$/, '');
	}

	return address;
};
