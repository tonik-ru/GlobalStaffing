import { writable } from "svelte/store";
import fetch from '../../services/utilities/fetch';
import { UpdateStore } from '../../services/utilities/stores'

const updateStore = new UpdateStore;

export const rulesData = writable(null);

export class Settings {

  getEventLog = async () => {
    const response = await fetch.POST("getEventLog");
    if(response.ok){
      let res =  await response.json();
      console.log(res);
    }

  }
  getDevices = async () => {
    const response = await fetch.POST("getDevices");
    if(response.ok){
      let res =  await response.json();
      console.log(res);
      return res;
    }

  }

  getNotifications = async () => {
    const response = await fetch.POST("getNotifications");
    if(response.ok){
      let res =  await response.json();
      console.log(res);
      return res;
    }
  }

  saveNotifications = async (notifyObj) => {
    let {
      NotifyPaymentSMS,
    NotifyPaymentEmail,
    NotifyPaymentCompleteSMS,
    NotifyPaymentCompleteEmail,
    NotifyIncomeSMS,
    NotifyIncomeEmail,
    NotifyNewPayeeSMS,
    NotifyNewPayeeEmail
    } = notifyObj;
    // getting error on passing values
    const response = await fetch.POST("saveNotifications", {NotifyPaymentSMS: true} );

    if(response.ok){
      let res =  await response.json();
      console.log(res);
      return res;
    }
  }


}

export class UserSettings {
  getUsers = async () => {
    const response = await fetch.POST("getUsers", {users: true})
    if(response.ok) {
      let res = await response.json();
      console.log(res)
      return res;
    }
  }

  reset2FA = async () => {
    
    const response = await fetch.POST("usersReset2fa", {id: "-1"})
    if(response.ok) {
      let res = await response.json();
      console.log(res)
      return res;
    }

  }

  changePassword = async (newPassObj) => {
    console.log(newPassObj);

    // const response = await fetch.POST("usersPassword", newPassObj)
    // if(response.ok) {
    //   let res = await response.json();
    //   console.log(res)
    //   return res;
    // }
  }

  changePin = async (newPinObj) => {
    console.log(newPinObj);
    
    // const response = await fetch.POST("usersResetPin", newPassObj)
    // if(response.ok) {
    //   let res = await response.json();
    //   console.log(res)
    //   return res;
    // }
  }

  invalidateDevice = async () => {
    const response = await fetch.POST("usersInvalidateDevice", {})
    if(response.ok) {
      let res = await response.json();
      console.log(res)
    }    
  }

  saveNotification = async () => {
    const response = await fetch.POST("usersSaveNotifications", {})
    if(response.ok) {
      let res = await response.json();
      console.log(res)
    }
  }

}

export class Approvals {

  getRulesData = async () => {
    const response = await fetch.POST("usersTransactionApprovalRules", {})
    // const response = await fetch.POST("getApprovalRules", {})
    if(response.ok) {
      // rulesData = await response.json();

      updateStore.store = rulesData;
      updateStore.value = await response.json();
      updateStore.update();
    }
    return undefined;

	}


}
