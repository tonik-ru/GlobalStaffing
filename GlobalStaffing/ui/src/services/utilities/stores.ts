import { writable, derived } from 'svelte/store';

// GENERAL STORES
export const sessionSettings = writable(undefined);
export const accountInformation = derived(sessionSettings, $sessionSettings => {
    const newObj = {
        availableFunds: $sessionSettings.availableFunds,
        escrow: $sessionSettings.escrow,
        customerName: $sessionSettings.customerName,
        firstName: $sessionSettings.firstName,
        isLoggedIn: $sessionSettings.isLoggedIn,
        isSuperUser: $sessionSettings.isSuperUser,
        isMasterUser: $sessionSettings.isMasterUser,
        kycLevel: $sessionSettings.kycLevel,
        loginStatus: $sessionSettings.loginStatus,
    }
    return newObj;
});
export const tokenDate = derived(sessionSettings, $sessionSettings => $sessionSettings.tokenDt);
export const themeID = derived(sessionSettings, $sessionSettings => $sessionSettings.theme);
export const dictVersion = derived(sessionSettings, $sessionSettings => $sessionSettings.dictDt);
export const accountLocale = derived(sessionSettings, $sessionSettings => {
    const newObj2 = {
        locale: $sessionSettings.locale,
        currency: $sessionSettings.currency,
        cryptoDefault: $sessionSettings.cryptoDefault,
        decimals: $sessionSettings.decimals,
        currencyFormat: $sessionSettings.currencyFormat,
    }
    return newObj2;
});
export const balanceChange = writable(false);
