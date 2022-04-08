import { get } from 'svelte/store';
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';
import 'imask/esm/masked/dynamic'
import { accountLocale, publicTokens } from './stores'

export const truncate = (fullStr, strLen = 15, separator = "...") => {
    if (fullStr.length <= strLen) return fullStr;

    var sepLen = separator.length,
        charsToShow = strLen - sepLen,
        frontChars = Math.ceil(charsToShow/2),
        backChars = Math.floor(charsToShow/2);

    return fullStr.substr(0, frontChars) + 
           separator + 
           fullStr.substr(fullStr.length - backChars);

}

export const isStableCoin = (currency: string) => {
    let isStableCoin = false;
    if (currency.toLowerCase().startsWith("usd") || currency.toLowerCase().startsWith("eur")) {
        isStableCoin = true;
    }
    return isStableCoin;
}

const handleForceCurrency = (currency) => {
    let c = currency.split("-")[currency.toLowerCase().startsWith("currency") ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network)
    if (c && !isStableCoin(currency)) {
        return "x " + c; // x ETH, x BTC...
    } else {
        return undefined;
    } 
}

const getCoinDecimalLength = (currency?) => {
    if (!currency) return 2;
    let c = currency.split("-")[currency.toLowerCase().startsWith("currency") ? 1 : 0]; // two cases exist: currency-USDC and USDC-ETH (coin-network
    let _publicTokens = get(publicTokens);
    let filterredPT = _publicTokens.filter(pt => pt.coinCode == c);
    if (filterredPT.length > 0) {
        return filterredPT[0].decimals
    } else {
        return 2;
    }
}

export default class Format {
    Currency(inputElement, currency?) { 
        const accLocale = get(accountLocale);
        let decimal = accLocale.decimals ? accLocale.decimals : ".";
        let thousandsSep = decimal == "." ? "," : ".";
        let ref = inputElement;
        let setNew = true;
        if (ref.dataset.imask) {
            setNew = false;
        }
        ref.dataset.imask = true;

        let maskOptions = imaskCurrencyFormat(ref, currency);
        
        let mask;
        if (setNew) {
            mask = IMask(ref, maskOptions);
            // ref.addEventListener('IMASKDestroy', () => {
            //     mask.destroy();
            // });
        } else {
            console.log("format update handler ms-add");
            // const event = new Event('IMASKDestroy');
            // ref.dispatchEvent(event);
            // mask = IMask(ref, maskOptions);
            mask.updateValue();

        }

        ref.addEventListener("IMASKUpdate", (event) => {
            if (event.detail.format) currency = event.detail.format;
            if (event.detail.amount) {
                mask.value = String(event.detail.amount)
            } else {
                if (ref.value) { // only if amount there, otherwise it was cleared
                    ref.value = mask.unmaskedValue
                } else {
                    mask.value = ""
                }
            }
            
            setTimeout(() => {
                if (currency && !event.detail.amount) {
                    let maskOptions = imaskCurrencyFormat(ref, currency);
                    mask.updateOptions(maskOptions);
                }
            }, 10)
        })

        mask.on("complete", function () {
            if (ref) {
                ref.setAttribute("value-nomask", mask.unmaskedValue);
                const event = new CustomEvent('IMASK_UPDATED_UPDATEREF');
                ref.dispatchEvent(event);
            }
        });

        mask.on("accept", () => {
            // console.log(mask);
            //ref.value = ref.value.replace(/[^0-9.]/g, '');
            //console.log(mask.value);
        });

        ref.onfocus = function() {
            this.select();
        }

        ref.onpaste = function (e) {
            mask.value = ""
            mask.destroy();
            ref.dataset.prepare = true;
            //ref.value = ref.value.replace(/[^0-9.]/g, '');
            setTimeout(() => {
                let maskOptions = imaskCurrencyFormat(ref, currency);
                // mask.updateOptions(maskOptions);
                mask = IMask(ref, maskOptions);
                //mask.value = ref.value
                // mask.updateValue();
                delete ref.dataset.prepare;
            },10)
        }

        // ref.oninput = function (e) {
        //     console.log("input");
            
        // };

        ref.onchange = function (e) {
            console.log("chnaagwe");
            
        }
    }
}

const imaskCurrencyFormat = (ref,currency?) => {
    const accLocale = get(accountLocale);
    let forcedCurrency = "";
    let isStable = true;
    if (currency) {
        forcedCurrency = handleForceCurrency(currency);
        isStable = isStableCoin(currency);
    }

    let format = forcedCurrency ? forcedCurrency : accLocale.currencyFormat ? accLocale.currencyFormat : "$x";
    let decimal = accLocale.decimals ? accLocale.decimals : ".";
    let thousandsSep = decimal == "." ? "," : ".";
    if (ref != undefined && ref.value != undefined && ref.value.indexOf(format.split("x")[0]) > -1) {
        ref.value = ref.value.replace(format.split("x")[0],"").replace(thousandsSep == "." ? /./g : /,/g, '');
    }

    let maskOptions = {
        mask: [
            { mask: ''},
            {
                mask: format,
                prepare: function (str, event) {
                    if (ref.dataset.prepare) {
                        return str.replace(thousandsSep, "");
                    } else {
                        return str;
                    }
                },
                lazy: false,
                blocks: {
                x: {
                    mask: Number,
                    scale: 8,  // digits after point, 0 for integers
                    signed: false,  // disallow negative
                    thousandsSeparator: thousandsSep,  // any single char
                    padFractionalZeros: false,  // if true, then pads zeros at end to the length of scale
                    normalizeZeros: true,  // appends or removes zeros at ends
                    radix: decimal == "." ? "." : ",",  // fractional delimiter
                    mapToRadix: [",","."]  // symbols to process as radix
                }
                }
            }
        ]
    }

    return maskOptions;
}

export class FormatString {
    static Currency(string, currency?) {
        if (string == undefined || string == null) return "";
        const accLocale = get(accountLocale);
        let forcedCurrency = "";
        let isStable = true;
        if (currency) {
            forcedCurrency = handleForceCurrency(currency)
            isStable = isStableCoin(currency);
        }
        let format = forcedCurrency ? forcedCurrency : accLocale.currencyFormat ? accLocale.currencyFormat : "$x";
        let locale = accLocale.locale ? accLocale.locale : "en-US";
        let decimal = accLocale.decimals ? accLocale.decimals : ".";
        string = string.toLocaleString(locale, { minimumFractionDigits:isStable ? 2 : 0, maximumFractionDigits: getCoinDecimalLength(currency) });
        
        let negative = false;
        if (string.startsWith("-")) {
            negative = true;
            string = string.substring(1);
        }
        
        if (format && format.indexOf("x") > -1) {
            string = format.replace("x", string);
        }
        if (negative) {
            string = "-" + string;
        }
        
        return string;
    }
    static Date(string, withTime = false) {
        const accLocale = get(accountLocale);
        let locale = accLocale.locale
        string = new Date(string).toLocaleDateString(locale);
		if(withTime) {
			string = new Date(string).toLocaleString(locale);
		}
        return string;
    }
}

export class Unformat {
    static GetRawNumber(string) {
        return string = string.replace(/[^0-9.]/g, '');
    }
    static Currency(string) {
        const accLocale = get(accountLocale);
        if (string != 0 && string != null && string != "" && typeof string != "number") {
            let decimal = accLocale.decimals ? accLocale.decimals : ".";
            let format = accLocale.currencyFormat ? accLocale.currencyFormat : "$x";
            string = string.replace(format.split("x")[0],'');
            if (decimal == ",") {
                string = string.replace(/./g, '');
            } else {
                string = string.replace(/,/g, '');
            }
            if (string.endsWith(".") || string.endsWith(",")) string = string.slice(0, -1);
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
}

export const round = (number, decimal) => {
    return Number(fixRounding(number,decimal))
}

// Math.fixRounding = function fixRounding(value, precision) {
//     var power = Math.pow(10, precision || 0);
//     return Math.round(value * power) / power;
// }

// export const round = (number, decimal) => {
//     Math.fixRounding(number, f3)
// }
