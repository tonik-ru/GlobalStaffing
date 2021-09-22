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

