import {StoreSettings} from '../utilities/general'
import IMask from 'imask';

export default class Format {
    Currency(inputElement) {
        let ref = inputElement;
        let o = new StoreSettings;
        let decimal = o["hDecimal"];
        let thousandsSep = decimal == "." ? "," : ".";
        if (ref != undefined && ref.value != undefined && ref.value.indexOf(o["hCurrencyFormat"].split("x")[0]) > -1) {
            ref.value = ref.value.replace(o["hCurrencyFormat"].split("x")[0],"").replace(thousandsSep == "." ? /./g : /,/g, '');
        }
        let maskOptions = {
            mask: o["hCurrencyFormat"], 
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
        let o = new StoreSettings;
        let format = o["hCurrencyFormat"];
        let locale = o["hLocale"];
        let decimal = o["hDecimal"];
        string = string.toLocaleString(locale,  {minimumFractionDigits: 2});
        string = format.replace("x", string);
        // if (decimal == ".") {
        //     string.replace(/\B(?=(\d{3})+(?!\d))/g, ",");
        // } else {
        //      string.replace(/\B(?=(\d{3})+(?!\d))/g, ".");
        // }
        return string;
    }
}

export class Unformat {
    static Currency(string) {
        if (string != 0 && string != null && string != "" && typeof string != "number") {
            let o = new StoreSettings;
            let decimal = o["hDecimal"];
            string = string.replace(o["hCurrencyFormat"].split("x")[0],'');
            if (decimal == ",") {
                string = string.replace(/./g, '');
            } else {
                string = string.replace(/,/g, '');
            }
            if (string.endsWith(".") || string.endsWith(",")) string = string.slice(0, -1);
        }
        return string;
    }
}