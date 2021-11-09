import {sessionSettings} from '../utilities/general'
import IMask from 'imask/esm/imask';
import 'imask/esm/masked/number';

export default class Format {
    Currency(inputElement) {
        let ref = inputElement;
        let o = sessionSettings();
        let decimal = o["decimals"];
        let thousandsSep = decimal == "." ? "," : ".";
        if (ref != undefined && ref.value != undefined && ref.value.indexOf(o["currencyFormat"].split("x")[0]) > -1) {
            ref.value = ref.value.replace(o["currencyFormat"].split("x")[0],"").replace(thousandsSep == "." ? /./g : /,/g, '');
        }
        let maskOptions = {
            mask: o["currencyFormat"], 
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
        let o = sessionSettings();
        let format = o["currencyFormat"];
        let locale = o["locale"];
        let decimal = o["decimals"];
        string = string.toLocaleString(locale,  {minimumFractionDigits: 2});
        string = format.replace("x", string);
        return string;
    }
    static Date(string) {
        let o = sessionSettings();
        let locale = o["locale"];
        string = new Date(string).toLocaleDateString(locale);
        return string;
    }
}

export class Unformat {
    static Currency(string) {
        if (string != 0 && string != null && string != "" && typeof string != "number") {
            let o = sessionSettings();
            let decimal = o["decimals"];
            string = string.replace(o["currencyFormat"].split("x")[0],'');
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