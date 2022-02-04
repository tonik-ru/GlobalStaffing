import Storage from '../../services/utilities/storage';
import { clearSession } from '../Login/services';
import { get } from 'svelte/store'
import { accountInformation } from '../../services/utilities/stores'

const storage = new Storage();
    
let storedRecents = storage.get("switchCRecent");
export const switchCustomer = async (id) => {
    let obj = [];
    if (storedRecents) {
        obj = JSON.parse(storedRecents);
    }
    obj.push(id)
    clearSession();
    storage.set("switchCRecent", JSON.stringify(obj))
    location.replace("/");
}

export const userInformation = async () => {
    let userInfo = get(accountInformation);
    return userInfo.firstName + " " + userInfo.customerName + " KYCLevel: " + userInfo.kycLevel;
}

export class Notifications {
    getNotifications = async () => {
       
        if (location.pathname.toLowerCase().startsWith("/login")) {
            return undefined;
        }

        let nObj = {};

        nObj["kycNeeded"] = true;

        return nObj;
        // updateStore.store = notifications;
        // updateStore.value = nObj;
        // updateStore.update();

    }
}