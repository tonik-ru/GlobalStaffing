import Storage from '../../services/utilities/storage';
import { clearSession } from '../Login/services';
import { get } from 'svelte/store'
import { accountInformation } from '../../services/utilities/stores';
import {approvals} from '../../services/utilities/stores';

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
    let userInfo = get(accountInformation);
    let getApprovals = get(approvals);
    if (location.pathname.toLowerCase().startsWith("/login")) {
      return undefined;
    }

    let nObj = {};
    nObj["showNotifications"] = false; // default turn off notifications // added below

    if (userInfo.kycApproved || (userInfo.kycSubmitted && !userInfo.kycRejectReasons )|| (storage.getCookie("kycSubmitted") && !userInfo.kycRejectReasons)) {
        nObj["kycNeeded"] = false;
    } else {
        nObj["kycNeeded"] = true;
        nObj["kycRejectReasons"] = userInfo.kycRejectReasons;
        nObj["showNotifications"] = true;
    }

    if (getApprovals && getApprovals.length > 0) {
        nObj["approvals"] = getApprovals;
        nObj["showNotifications"] = true;
    }


    return nObj;
    // updateStore.store = notifications;
    // updateStore.value = nObj;
    // updateStore.update();

  }
}