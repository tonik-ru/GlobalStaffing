import { get } from 'svelte/store';
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';
import 'imask/esm/masked/dynamic';
import { accountLocale, publicTokens } from './stores';

let accLocale = get(accountLocale);

export const truncate = (fullStr, strLen = 15, separator = '...') => {
	if (fullStr.length <= strLen) return fullStr;

	var sepLen = separator.length,
		charsToShow = strLen - sepLen,
		frontChars = Math.ceil(charsToShow / 2),
		backChars = Math.floor(charsToShow / 2);

	return fullStr.substr(0, frontChars) + separator + fullStr.substr(fullStr.length - backChars);
};

export const isStableCoin = (currency: string) => {
    let isStableCoin = false;
    if (currency.indexOf("-") > -1) {
        currency = currency.split("-")[1];
    }
	if (currency.toLowerCase().startsWith('usd') || currency.toLowerCase().startsWith('eur')) {
		isStableCoin = true;
	}
	return isStableCoin;
};

const handleForceCurrency = (currency) => {
	let c = currency.split('-')[currency.toLowerCase().startsWith('currency') ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network)
	if (c && !isStableCoin(currency)) {
		return 'x ' + c; // x ETH, x BTC...
	} else {
		return undefined;
	}
};

const getCoinDecimalLength = (currency?) => {
	if (!currency) return 2;
	let c = currency.split('-')[currency.toLowerCase().startsWith('currency') ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network
	let _publicTokens = get(publicTokens);
	if (!_publicTokens.length) {
		return 2;
	}
	let filterredPT = _publicTokens.filter((pt) => pt.coinCode == c);
	if (filterredPT.length > 0) {
		return filterredPT[0].decimals;
	} else {
		return 2;
	}
};

export default class Format {
    Currency(inputElement, format?: string | number) {
        // format as string = currency, format as number = decimals
		const accLocale = get(accountLocale);
		let decimal = accLocale.decimals ? accLocale.decimals : '.';
		let thousandsSep = decimal == '.' ? ',' : '.';
        let ref = inputElement;
        if (!ref) return;
		let setNew = true;
		if (ref && ref.dataset && ref.dataset.imask) {
			setNew = false;
		}
		ref.dataset.imask = true;

		let maskOptions = imaskCurrencyFormat(ref, format);

		let mask;
        if (setNew) {
			mask = IMask(ref, maskOptions);
			// ref.addEventListener('IMASKDestroy', () => {
			//     mask.destroy();
			// });
		} else {
			// const event = new Event('IMASKDestroy');
			// ref.dispatchEvent(event);
			// mask = IMask(ref, maskOptions);
			mask.updateValue();
		}


        ref.addEventListener('paste', (event) => {
            let clipboardData = event.clipboardData || window["clipboardData"];
            let pastedData = clipboardData.getData('Text');
            let stripped:number = number(pastedData)
            if (typeof stripped == "number" && stripped) {
                ref.value = stripped;
            }
        });

        ref.addEventListener('IMASKUpdate', (event) => {
            const { format, update, clear } = event.detail;
            let amount = event.detail.amount ? number(event.detail.amount) : undefined;
            if (clear) mask.value = '';
            if (amount) {
                mask.value = String(amount);
            }
            if (format && update) {
                let maskOptions = imaskCurrencyFormat(ref, format);
                mask.updateOptions(maskOptions);
            }
		});

        mask.on('complete', function () {
            if (ref) {
				ref.setAttribute('value-nomask', mask.unmaskedValue);
				const event = new CustomEvent('IMASK_UPDATED_UPDATEREF');
				ref.dispatchEvent(event);
            }
		});

        mask.on('accept', () => {
        });
	}
}

const imaskCurrencyFormat = (ref, format?:string|number) => {
	const accLocale = get(accountLocale);
	let forcedCurrency = '';
    let isStable = true;
	if (format && typeof format == "string") {
		forcedCurrency = handleForceCurrency(format);
		isStable = isStableCoin(format);
	}

	let formatSet = forcedCurrency ? forcedCurrency : accLocale.currencyFormat ? accLocale.currencyFormat : '$x';
	let decimal = accLocale.decimals ? accLocale.decimals : '.';
	let thousandsSep = decimal == '.' ? ',' : '.';
	if (ref != undefined && ref.value != undefined && ref.value.indexOf(formatSet.split('x')[0]) > -1) {
		ref.value = ref.value.replace(formatSet.split('x')[0], '').replace(thousandsSep == '.' ? /./g : /,/g, '');
    }
    
    let decimals = typeof format == "number" ? format : isStable ? 2 : 8;
    let maskOptions = {
            mask: [
                { mask: '' },
                {
                    mask: formatSet,
                    prepare: function (str, event) {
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
                            mapToRadix: [',', '.'], // symbols to process as radix
                        },
                    },
                },
            ],
        };
    
	return maskOptions;
};

export class FormatString {
	static Currency(string, currency?) {
		if (string == undefined || string == null) return '';
		const accLocale = get(accountLocale);
		let forcedCurrency = '';
		let isStable = true;
		if (currency) {
			forcedCurrency = handleForceCurrency(currency);
			isStable = isStableCoin(currency);
		}
		let format = forcedCurrency ? forcedCurrency : accLocale.currencyFormat ? accLocale.currencyFormat : '$x';
		let locale = accLocale.locale ? accLocale.locale : 'en-US';
		let decimal = accLocale.decimals ? accLocale.decimals : '.';
		string = string.toLocaleString(locale, { minimumFractionDigits: isStable ? 2 : 0, maximumFractionDigits: getCoinDecimalLength(currency) });

		let negative = false;
		if (string.startsWith('-')) {
			negative = true;
			string = string.substring(1);
		}

		if (format && format.indexOf('x') > -1) {
			string = format.replace('x', string);
		}
		if (negative) {
			string = '-' + string;
		}

		return string;
	}
	static Date(string, withTime = false) {
		const accLocale = get(accountLocale);
        let locale = accLocale.locale;
		// string = new Date(string).toLocaleDateString(locale);
		string = new Date(string).toLocaleDateString('en-US');
		if (withTime) {
			string = new Date(string).toLocaleString('en-US');
		}
		return string;
	}
}

export class Unformat {
	static GetRawNumber(string) {
		return (string = string.replace(/[^0-9.]/g, ''));
	}
	static Currency(string) {
		const accLocale = get(accountLocale);
		if (string != 0 && string != null && string != '' && typeof string != 'number') {
			let decimal = accLocale.decimals ? accLocale.decimals : '.';
			let format = accLocale.currencyFormat ? accLocale.currencyFormat : '$x';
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
	static Date(string) {
		let ticks = Number(new Date(string).getTime());
		if (ticks) string = ticks;
		return string;
	}
}

export const fixRounding = (number, precision) => {
	let power = Math.pow(10, precision || 0);
	return Math.round(number * power) / power;
};

export const round = (number, decimal) => {
	return Number(fixRounding(number, decimal));
};

export const number = (value: string | number) => {
    let num: number = 0;
    // prevents NaN
    if (typeof value == "string") {
        if (value == "." || value == ",") {
            num = 0;
        } else {
            let ston: any = value.replace(/^(-)|[^0-9.,]+/g, '$1');
            if (!accLocale) accLocale= get(accountLocale);
            let decimal = accLocale.decimals ? accLocale.decimals : '.';
            if (ston.indexOf(decimal == "." ? "," : ".") > -1) {
                ston = ston.replace(decimal == "." ? "," : ".", "");
            }
            if (ston === "" || ston == "." || ston == "," || ston == "-" ||ston == "+") {
                ston = 0;
            } else {
                num = Number(parseFloat(ston));
            }
        }
    } else {
        num = value;
    }
    return num;
} 

// Math.fixRounding = function fixRounding(value, precision) {
//     var power = Math.pow(10, precision || 0);
//     return Math.round(value * power) / power;
// }

// export const round = (number, decimal) => {
//     Math.fixRounding(number, f3)
// }
