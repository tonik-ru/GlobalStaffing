export const x0 = ex => (document.querySelector(ex) || 0);
export const x = ex => (document.querySelectorAll(ex) || 0);

export class StoreSettings {
    constructor() {
        let obj = [];
        let storedSettings = window["storeSettings"];
        if (storedSettings == undefined ) {
            obj["hDecimal"] = x0("#hDecimal").value || ".";
            obj["hCurrencyFormat"] = x0("#hCurrencyFormat").value || "$x";
            obj["hCurrency"] = x0("#hCurrency").value || "USD-";
            obj["hCryptoDefault"] = x0("#hCryptoDefault").value || "USDC-ETH";
            obj["hLocale"] = x0("#hLocale").value || "en-US";
        } else {
            obj = storedSettings;
        }
        return obj;
    }
}

export const Selectors = {
    BBAInputs: ".bbInput > input",
    BBADropdowns: ".bbDD > .gsContextMenu"
};

export function device() {
    if (window != undefined && window.outerWidth != undefined) {
            let width = window.outerWidth;
            let device = "desktop";
            if (width < 768) {
                device = "mobile";
            } else if (width >= 768 && width < 991) {
                device = "tablet";
            } else if (width >= 992) {
                device = "desktop";
            }

            return device;
        }
}

export function debounce(func, time){
    var time = time || 100; // 100 by default if no param
    var timer;
    return function(event){
        if(timer) clearTimeout(timer);
        timer = setTimeout(func, time, event);
    };
}
