import fetch from './fetch';

export const x0 = ex => (document.querySelector(ex) || 0);
export const x = ex => (document.querySelectorAll(ex) || 0);

export async function downloadSettings(settings = {language: "en"}) {
    let obj = [];
    const response = await fetch.POSTJSONSILENT("sessionSettings", settings);
    if (response.ok) {
        let r = await response.json();
        obj["decimals"] = r.decimals;
        obj["currencyFormat"] = r.currencyFormat;
        obj["currency"] = r.currency;
        obj["cryptoDefault"] = r.cryptoDefault;
        obj["locale"] = r.locale;
        obj["theme"] = r.theme;
        obj["dictDt"] = r.dictDt;
        obj["isLoggedIn"] = r.isLoggedIn;
        obj["firstName"] = r.firstName;
        obj["customerName"] = r.customerName;
        obj["isMasterUser"] = r.isMasterUser;
        obj["isSuperUser"] = r.isSuperUser;
        obj["escrow"] = r.escrow;
    }
    return obj;
}

export function storeSettings() {
    let obj = [];
    let storedSettings = window["storeSettings"];
    if (storedSettings) {
        obj["decimals"] = storedSettings["decimals"] //x0("#decimals").value || ".";
        obj["currencyFormat"] = storedSettings["currencyFormat"] //x0("#currencyFormat").value || "$x";
        obj["currency"] = storedSettings["currency"] // x0("#currency").value || "USD-";
        obj["cryptoDefault"] = storedSettings["cryptoDefault"] // x0("#cryptoDefault").value || "USDC-ETH";
        obj["locale"] = storedSettings["locale"] // x0("#locale").value || "en-US";
        obj["theme"] = storedSettings["theme"] //x0("#theme").value || "1";
        obj["isLoggedIn"] = storedSettings["isLoggedIn"] //x0("#theme").value || "1";
        obj["firstName"] = storedSettings["firstName"] //x0("#theme").value || "1";
        obj["customerName"] = storedSettings["customerName"] //x0("#theme").value || "1";
        obj["isMasterUser"] = storedSettings["isMasterUser"] //x0("#theme").value || "1";
        obj["isSuperUser"] = storedSettings["isSuperUser"] //x0("#theme").value || "1";
        obj["escrow"] = storedSettings["escrow"] //x0("#theme").value || "1";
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
