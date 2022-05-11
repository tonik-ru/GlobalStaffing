import { writable, derived } from 'svelte/store';

// GENERAL STORES
export const sessionSettings = writable(undefined);
export const accountInformation = derived(sessionSettings, $sessionSettings => {
    if ($sessionSettings == undefined) {return undefined;}
    const newObj = {
        uid: $sessionSettings.uid,
        cid: $sessionSettings.cid,
        escrow: $sessionSettings.escrow,
        emailAddress: $sessionSettings.emailAddress,
        customerName: $sessionSettings.customerName,
        customerState: $sessionSettings.customerState,
        firstName: $sessionSettings.firstName,
        isLoggedIn: $sessionSettings.isLoggedIn,
        isSuperUser: $sessionSettings.isSuperUser,
        isMasterUser: $sessionSettings.isMasterUser,
        kycLevel: $sessionSettings.kycLevel,
        kycApproved: $sessionSettings.kycApproved,
        kycSubmitted: $sessionSettings.kycSubmitted,
        kycRejectReasons: $sessionSettings.kycRejectReasons,
        loginStatus: $sessionSettings.loginStatus,
        systemState: $sessionSettings.systemState,
        captchaNeeded: $sessionSettings.captchaNeeded,
        publicInvoice: $sessionSettings.publicInvoice,
        pendingInvoices: $sessionSettings.pendingInvoices
    }
    return newObj;
});
export const approvals = derived(sessionSettings, $sessionSettings => $sessionSettings.approvals);
export const tokenDate = derived(sessionSettings, $sessionSettings => $sessionSettings.tokenDt);
export const themeID = derived(sessionSettings, $sessionSettings => $sessionSettings.theme);
export const dictVersion = derived(sessionSettings, $sessionSettings => $sessionSettings.dictDt);
export const accountLocale = derived(sessionSettings, $sessionSettings => {
    if ($sessionSettings == undefined) {return undefined;}
    const newObj = {
        locale: $sessionSettings.locale,
        currency: $sessionSettings.currency,
        cryptoDefault: $sessionSettings.cryptoDefault,
        decimals: $sessionSettings.decimals,
        currencyFormat: $sessionSettings.currencyFormat,
    }
    return newObj;
});
export const gasInfo = derived(sessionSettings, $sessionSettings => {
    if ($sessionSettings == undefined) {return undefined;}
    const newObj = {
        gasPrices: $sessionSettings.gasPrices,
    }
    return newObj;
});
export const balanceChange = writable(false);

export const accounts = writable([]);
export const availableAssets = writable(undefined);
export const documentTitle = writable(undefined);
export const publicTokens = derived(sessionSettings, $sessionSettings => {
    if ($sessionSettings == undefined) { return undefined; }
    let publicTokens = $sessionSettings.publicTokens && $sessionSettings.publicTokens.length > 0 ? $sessionSettings.publicTokens : undefined;
    if (publicTokens) {
        publicTokens = publicTokens.filter(item => item.network != "TRX")
        return publicTokens;
    }
});

class StoreObjectData {
    object?: string; // content/object of a store
    key?: string; // optional key if object of objects
    value: any; // value for selected object/key OR whole object
}
class StoreObject extends StoreObjectData {
    store: any; // select existing writable store
}
class MultiStoreObject {
    store: any; // select existing writable store
    set: Array<StoreObjectData> = []
}
export class UpdateStore extends StoreObject {
    update = () => {
        if (this.store != undefined) {
            this.store.update(value => {
                if (this.object) {
                    
                    if (this.key) {
                        if (this.key.split(".").length > 1) {
                            let selector = this.key.split(".")
                            if (selector.length == 1) {
                                value[this.object][selector[0]] = this.value;
                            } else if (selector.length == 2) {
                                value[this.object][selector[0]][selector[1]] = this.value;
                            } else if (selector.length == 3) {
                                value[this.object][selector[0]][selector[1]][selector[2]] = this.value;
                            }
                        } else {
                            value[this.object][this.key] = this.value;
                        }
                    } else {
                        if (this.object.split(".").length > 1) {
                                let selector = this.object.split(".")
                                if (selector.length == 1) {
                                    value[selector[0]] = this.value;
                                } else if (selector.length == 2) {
                                    value[selector[0]][selector[1]] = this.value;
                                } else if (selector.length == 3) {
                                    value[selector[0]][selector[1]][selector[2]] = this.value;
                                }
                            } else {
                                value[this.object] = this.value;
                            }
                    }
                } else {
                    value = this.value;
                }
                this.store = undefined;
                this.object = undefined;
                this.key = undefined;
                this.value = undefined;
                return value;
			});
		}
	}
}

/* Example of multiUpdateStore use:

    multiUpdateStore.store = HelpdeskInterface;
    multiUpdateStore.set = [
        { object: "ticket", value: _HelpdeskMethods.ticket },
        {object: "objects", key:"ticketAttachment", value:_HelpdeskMethods.objects.ticketAttachment},
        {object: "objects", key:"modal", value:_HelpdeskMethods.objects.modal}
    ]
multiUpdateStore.update();

*/
export class MultiUpdateStore extends MultiStoreObject {
    update = () => {
		if (this.store != undefined) {
            this.store.update(value => {
                for (let set of this.set) {
                    if (!set) continue;
                    if (set.object) {
                        if (set.key) {
                            if (set.key.split(".").length > 1) {
                                let selector = set.key.split(".")
                                if (selector.length == 1) {
                                    value[set.object][selector[0]] = set.value;
                                } else if (selector.length == 2) {
                                    value[set.object][selector[0]][selector[1]] = set.value;
                                } else if (selector.length == 3) {
                                    value[set.object][selector[0]][selector[1]][selector[2]] = set.value;
                                }
                            } else {
                                value[set.object][set.key] = set.value;
                            }
                        } else {
                            if (set.object.split(".").length > 1) {
                                let selector = set.object.split(".")
                                if (selector.length == 1) {
                                    value[selector[0]] = set.value;
                                } else if (selector.length == 2) {
                                    value[selector[0]][selector[1]] = set.value;
                                } else if (selector.length == 3) {
                                    value[selector[0]][selector[1]][selector[2]] = set.value;
                                }
                            } else {
                                value[set.object] = set.value;
                            }
                        }
                    } else {
                        value = set.value;
                    }
                }
                console.log(value);
                this.store = undefined;
                this.set = undefined;
                return value;
			});
		}
	}
}
/*
const updateStore = new UpdateStore;
updateStore.store = HelpdeskInterface;
updateStore.object = "objects";
updateStore.key = "tickets";
updateStore.value = tickets;
updateStore.update();
*/