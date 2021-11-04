import fetch from './fetch';

export const x0 = ex => (document.querySelector(ex) || 0);
export const x = ex => (document.querySelectorAll(ex) || 0);

export async function downloadSettings(settings = {language: "en"}) {
    let obj = [];
    const response = await fetch.POSTJSONSILENT("sessionSettings", settings);
    if (response.ok) {
        let r = await response.json();
        obj["hDecimal"] = r.decimals;
        obj["hCurrencyFormat"] = r.currencyFormat;
        obj["hCurrency"] = r.currency;
        obj["hCryptoDefault"] = r.cryptoDefault;
        obj["hLocale"] = r.locale;
        obj["hTheme"] = r.theme;
        obj["dictDate"] = r.dictDt;
    }
    return obj;
}

export function storeSettings() {
    let obj = [];
    let storedSettings = window["storeSettings"];
    if (storedSettings) {
        obj["hDecimal"] = storedSettings["hDecimal"] //x0("#hDecimal").value || ".";
        obj["hCurrencyFormat"] = storedSettings["hCurrencyFormat"] //x0("#hCurrencyFormat").value || "$x";
        obj["hCurrency"] = storedSettings["hCurrency"] // x0("#hCurrency").value || "USD-";
        obj["hCryptoDefault"] = storedSettings["hCryptoDefault"] // x0("#hCryptoDefault").value || "USDC-ETH";
        obj["hLocale"] = storedSettings["hLocale"] // x0("#hLocale").value || "en-US";
        obj["hTheme"] = storedSettings["hTheme"] //x0("#hTheme").value || "1";
    } 
    return obj;
}

export const Selectors = {
    bbInput: ".bbInput > input",
    bbDD: ".bbDD > .gsContextMenu",
    bbToggle: ".bbToggle",
    bbToggleGroup: ".bbToggleGroup",
    bbCB: ".bbCB"
    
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

export function arraysEqual(a, b) {
  if (a === b) return true;
  if (a == null || b == null) return false;
  if (a.length !== b.length) return false;

  // If you don't care about the order of the elements inside
  // the array, you should sort both arrays here.
  // Please note that calling sort on an array will modify that array.
  // you might want to clone your array first.

  for (var i = 0; i < a.length; ++i) {
    if (a[i] !== b[i]) return false;
  }
  return true;
}
