import { get } from 'svelte/store';
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';
import 'imask/esm/masked/dynamic';
import 'imask/esm/masked/pattern';
import { accountLocale, publicTokens } from './stores';
import type { InputMask } from 'imask/esm/index';

declare global {
	interface Window {
		clipboardData?: any;
	}
}

let accLocale = get(accountLocale);

export const truncate = (fullStr: string, strLen = 15, separator = '...') => {
	if (!fullStr || fullStr.length <= strLen) return fullStr;

	const sepLen = separator.length,
		charsToShow = strLen - sepLen,
		frontChars = Math.ceil(charsToShow / 2),
		backChars = Math.floor(charsToShow / 2);

	return fullStr.substr(0, frontChars) + separator + fullStr.substr(fullStr.length - backChars);
};

export const capitalize = (word) => {
	return word.charAt(0).toUpperCase() + word.slice(1);
};

export const isStableCoin = (currency: string) => {
	let isStableCoin = false;
	if (currency.indexOf('-') > -1) {
		currency = currency.split('-')[1];
	}
	if (currency.toLowerCase().startsWith('usd') || currency.toLowerCase().startsWith('eur')) {
		isStableCoin = true;
	}
	return isStableCoin;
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
	const _publicTokens = get(publicTokens);
	if (!_publicTokens?.length) {
		return minDecimal;
	}
	const filterredPT = _publicTokens.filter((pt: iCryptoCoinView1) => pt.coinCode == c);
	if (filterredPT.length > 0) {
		return filterredPT[0].decimals;
	} else {
		return minDecimal;
	}
};

export default class Format {
	Currency(inputElement: any, format?: '' | String | 'currency' | '%' | 'int%', input = false) {
		// format as string = currency, format as number = decimals
		const ref = inputElement;
		if (!ref) return;
		let setNew = true;
		if (ref && ref.dataset && ref.dataset.imask) {
			setNew = false;
		}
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
				const pastedData = clipboardData.getData('Text');
				const stripped: number = number(pastedData);
				if (typeof stripped == 'number' && stripped) {
					ref.value = stripped;
					mask.value = String(stripped);
				}
			});
			ref.dataset.lp = true;
		}

		if (!ref.dataset.lmu) {
			ref.addEventListener('IMASKUpdate', (event: any) => {
				console.log('imask update');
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

					console.log('imaskupdate', mask);

					if (!clear && amount) {
						mask.value = String(amount);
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
			console.log('imask complete', mask, ref);
			if (ref) {
				ref.setAttribute('value-nomask', mask._unmaskedValue);
				const event = new CustomEvent('IMASK_UPDATED_UPDATEREF');
				ref.dispatchEvent(event);
			}
		});

		mask.on('accept', () => {});

		return mask;
	}
}

const handleSpecialCases = (ref: any, format?: '' | String | 'currency' | '%' | 'int%') => {
	return { ref, format };
};

const imaskCurrencyFormat = (ref: any, format?: '' | String | 'currency' | '%' | 'int%', input = false) => {
	const minDecimal = input ? 8 : 2;
	const accLocale = get(accountLocale);
	let forcedCurrency = '';
	let isStable = true;
	if (format && typeof format == 'string') {
		forcedCurrency = handleForceCurrency(format, false) || '';
		isStable = isStableCoin(format);
	}

	const sc = handleSpecialCases(ref, format);
	ref = sc.ref;
	if (format) {
		format = sc.format;
	}

	const formatSet = forcedCurrency ? forcedCurrency : accLocale?.currencyFormat ? accLocale.currencyFormat : '$x';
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
						return str.replace(thousandsSep, '');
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
}

export class FormatString {
	static Currency(string: any, config: iCurrencyConfig = {}) {
		// set defaults

		if (config.currency === undefined) config.currency = '';
		if (config.isInput === undefined) config.isInput = false;
		if (config.forceCrypto === undefined) config.forceCrypto = false;
		if (config.showCurrency === undefined) config.showCurrency = true;

		const minDecimal = config.isInput ? 8 : 2;
		if (string == undefined || string == null) return '';
		const accLocale = get(accountLocale);
		let forcedCurrency = '';
		let isStable = true;
		if (config.currency) {
			forcedCurrency = handleForceCurrency(config.currency, config.forceCrypto) || '';
			isStable = config.forceCrypto ? false : isStableCoin(config.currency);
		}

		const format = forcedCurrency ? forcedCurrency : accLocale?.currencyFormat ? accLocale.currencyFormat : '$x';
		const locale = accLocale?.locale ? accLocale.locale : 'en-US';
		const decimal = accLocale?.decimals ? accLocale.decimals : '.';
		string = string.toLocaleString(locale, { minimumFractionDigits: isStable ? minDecimal : 0, maximumFractionDigits: getCoinDecimalLength(config.currency) });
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

		return string;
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

	static DateWithTime(string: Date | string | undefined, withTime = false) {
		const accLocale = get(accountLocale);
		const locale = accLocale?.locale;
		// string = new Date(string).toLocaleDateString(locale);
		if (string) {
			string = new Date(string).toLocaleDateString('en-US', { hour: 'numeric', minute: 'numeric', hour12: true });
			if (withTime) {
				string = new Date(string).toLocaleString('en-US');
			}
		}
		return string;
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
		const ticks = Number(new Date(string).getTime());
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

export const number = (value: string | number) => {
	let num = 0;
	// prevents NaN
	if (typeof value == 'string') {
		if (value == '.' || value == ',') {
			num = 0;
		} else {
			let ston: any = value.replace(/^(-)|[^0-9.,]+/g, '$1');
			if (!accLocale) accLocale = get(accountLocale);
			const thousandsSep = accLocale?.thousands ? accLocale.thousands : ',';
			if (thousandsSep === '.') {
				ston = ston.replaceAll('.', '');
			} else if (thousandsSep === ',') {
				ston = ston.replaceAll(',', '');
			} else if (thousandsSep === ' ') {
				ston = ston.replaceAll(' ', '');
			}
			if (ston === '' || ston == '.' || ston == ',' || ston == '-' || ston == '+') {
				ston = 0;
			} else {
				num = Number(parseFloat(ston));
			}
		}
	} else {
		num = value;
	}
	return num;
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
