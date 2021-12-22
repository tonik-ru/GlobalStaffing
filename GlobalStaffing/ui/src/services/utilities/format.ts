import Data from '../utilities/data'
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';

const settings = new Data().get("sessionSettings");

export const truncate = (fullStr, strLen = 19, separator = "...") => {
    if (fullStr.length <= strLen) return fullStr;

    var sepLen = separator.length,
        charsToShow = strLen - sepLen,
        frontChars = Math.ceil(charsToShow/2),
        backChars = Math.floor(charsToShow/2);

    return fullStr.substr(0, frontChars) + 
           separator + 
           fullStr.substr(fullStr.length - backChars);

}

export default class Format {
    Currency(inputElement) {
        let ref = inputElement;
        let decimal = settings["decimals"];
        let thousandsSep = decimal == "." ? "," : ".";
        if (ref != undefined && ref.value != undefined && ref.value.indexOf(settings["currencyFormat"].split("x")[0]) > -1) {
            ref.value = ref.value.replace(settings["currencyFormat"].split("x")[0],"").replace(thousandsSep == "." ? /./g : /,/g, '');
        }
        let maskOptions = {
            mask: settings["currencyFormat"], 
            blocks: {
                x: {
                    mask: Number,
                    scale: 2,  // digits after point, 0 for integers
                    signed: false,  // disallow negative
                    thousandsSeparator: ',',  // any single char
                    padFractionalZeros: false,  // if true, then pads zeros at end to the length of scale
                    normalizeZeros: true,  // appends or removes zeros at ends
                    radix: '.',  // fractional delimiter
                    mapToRadix: [','],  // symbols to process as radix
                }
            }
        };
        let mask = IMask(ref, maskOptions);
        mask.on("complete", function () {
            if (ref) {
                ref.setAttribute("value-nomask", mask.unmaskedValue);
            }
        });
        ref.onfocus = function() {
            this.select();
        }
    }
}

export class FormatString {
    static Currency(string) {
        let format = settings["currencyFormat"];
        let locale = settings["locale"];
        let decimal = settings["decimals"];
        string = string.toLocaleString(locale, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        let negative = false;
        if (string.startsWith("-")) {
            negative = true;
            string = string.substring(1);
        }
        string = format.replace("x", string);
        if (negative) {
            string = "-" + string;
        }
        return string;
    }
    static Date(string) {
        let locale = settings["locale"];
        string = new Date(string).toLocaleDateString(locale);
        return string;
    }
}

export class Unformat {
    static Currency(string) {
        if (string != 0 && string != null && string != "" && typeof string != "number") {
            let decimal = settings["decimals"];
            string = string.replace(settings["currencyFormat"].split("x")[0],'');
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

