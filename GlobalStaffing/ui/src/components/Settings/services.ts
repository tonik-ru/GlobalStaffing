import { writable, get } from "svelte/store";
import clone from 'just-clone';
import fetch from '../../services/utilities/fetch';
import { UpdateStore } from '../../services/utilities/stores'
import { Fullpageloader } from '../../services/loaders';

const updateStore = new UpdateStore;
const SettingsMethods = {
    states: {
        authenticate: false,
        deviceInvalidated: false,
        userRemoved: false,
        emailInvite: false,
        userInvite: false,
        saveReplenish: false,
        resetQbCache: false,
        saveSuccess: false,
        payeesRestrict: false,
  },
  objects: {
      modalMessage : undefined,
      modalType : undefined,
      openModal: false,
      qburl: null,
  },
  data: {
        devices: [],
        users: {
            users: [],
            invites: []
        },
        userData : undefined,
		authentication: {},
        customer: {},
        activities: [],
        transactionFees: [],
        transactions: [],
        profiles: [],
        notifications: {},
        lookup: {},
    },
    modal: {
        open: false,
        name: "",
        title: ""
    }
  
}

export const rulesData = writable(null);

export const SettingsInterface = writable(clone(SettingsMethods));

const _updateStore = (value) => {
	updateStore.store = SettingsInterface; // as our store same for this service
	updateStore.value = value;
	updateStore.update();
}

export class Settings {

  getSettingsData = async () => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POSTJSON("getSettingsData", {});

    if(response.ok){
      let res =  await response.json();
      _SettingsInterface.data.customer = res.customer;
      _updateStore(_SettingsInterface);
    //   updateStore.store = SettingsInterface;
    //   updateStore.value = _SettingsInterface;
    //   updateStore.update();
    }
  }

  getEventLog = async () => {
    const _SettingsInterface = get(SettingsInterface);

    const response = await fetch.POSTJSON("getEventLog", {});
    if(response.ok){
      let res =  await response.json();
      _SettingsInterface.data.activities = res;

      updateStore.store = SettingsInterface;
      updateStore.value = _SettingsInterface;
      updateStore.update();
    }

  }

  getDevices = async () => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getDevices");

    if(response.ok){
      	let res =  await response.json();
      	_SettingsInterface.data.devices = res.reverse(); // reverse for newest first
		_updateStore(_SettingsInterface);

      	return res;
    }
    

  }

  saveDevices = async (device) => {

    const response = await fetch.POST("saveDevices", {ids: device.id, name: device.deviceName });
    if(response.ok){
      let res =  await response;
      return res;
    }

  }

  invalidateDevice = async (device) => {

    const response = await fetch.POST("usersInvalidateDevice", {ids: device.id });
    if(response.ok){
      let res =  await response;
      this.getDevices();
      return res;
    }

  }

  getNotifications = async () => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getNotifications");
    if(response.ok){
      let res =  await response.json();
      _SettingsInterface.data.notifications = res;

      updateStore.store = SettingsInterface;
      updateStore.value = _SettingsInterface;
      updateStore.update();
    }
  }

  saveNotifications = async (notification) => {
    
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POSTJSON("saveNotifications", {notification, authentication: {} } );
    _SettingsInterface.objects.modalMessage = undefined;

    if(response.ok){
      let res =  await response.json();
    //   _SettingsInterface.objects.modalMessage = 'Notifications saved successfully';
    //   _SettingsInterface.objects.modalType = 'success';
	  return res;
    }else{
      let res =  await response.json();
      _SettingsInterface.objects.modalMessage = res.errors[0].Value;
      _SettingsInterface.objects.modalType = 'error';
	  _SettingsInterface.objects.openModal = true;
    }
    updateStore.store = SettingsInterface;
    updateStore.value = _SettingsInterface;
    updateStore.update();
  }

  /*
  * sometimes we need to use the store value
  * so we can pass only true to use alreayd binded value
  * like this saveCustomer(true)
  * and for passing customer object saveCustomer(false, customer)
  */
  saveCustomer = async (store_data = false, customer?) => {
    const _SettingsInterface = get(SettingsInterface);
    if(store_data){
      customer = _SettingsInterface.data.customer;
    }

    const response = await fetch.POSTJSON("saveCustomer", {customer: customer});
    if(response.ok){
      // let res =  await response.json();
      /* response if ok
      {
        "qbPublicURL": null,
        "qbPrivateURL": null
      }
      */
      _SettingsInterface.states.saveSuccess = true;
      // updateStore.store = SettingsInterface;
      // updateStore.value = _SettingsInterface;
      // updateStore.update();
      
      //so need to call getSettingsData to update the customer
      this.getSettingsData();

      
    }
  }

  resetQBCache = async () => {
    
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("resetQbCache");
    if(response.ok){
      _SettingsInterface.states.resetQbCache = true;
      updateStore.store = SettingsInterface;
      updateStore.value = _SettingsInterface;
      updateStore.update();
    }
  }

  getLookupData = async () => {

    const _SettingsInterface = get(SettingsInterface);
    let customer = _SettingsInterface.data.customer; // needed for getting QB url
    const response = await fetch.POST("settingsGetLookupData");
    const QBresponse = await fetch.POSTJSON("saveCustomer", {getQBurl: true, customer });
    
    if(response.ok){
      let res =  await response.json();
      _SettingsInterface.data.lookup = res;
    }

    if(QBresponse.ok){
      let res =  await QBresponse.json();
      console.log(res)
      _SettingsInterface.objects.qburl = res;
    }
    
    updateStore.store = SettingsInterface;
    updateStore.value = _SettingsInterface;
    updateStore.update();

  }

  addQBCategory = async (category) => {
    let catObj = {
      categoryType: 4,
      accountType: 10,
      privateCategory: true,
      publicCategory: false,
      name: category
    }

    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POSTJSON("newQBcategory", catObj);

    if(response.ok){
      let res =  await response.json();
      // _SettingsInterface.data.transactionFees = res;
      // updateStore.store = SettingsInterface;
      // updateStore.value = _SettingsInterface;
      console.log(res);
    }
  }
}

export class UserSettings {


    getUsers = async () => {
        Fullpageloader();
        
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON("getUsers", {users: true, invites: true});
        if(response.ok) {
        let res = await response.json();
        _SettingsInterface.data.users = res;
        console.log(res)
        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
        
        return res;
        }
    }

    openUser = (type,user?) => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.modal.open = true;
        if (type == 1) {
            _SettingsInterface.data.userData = {};
            _SettingsInterface.modal.name = "inviteUserModal";
            _SettingsInterface.modal.title = "Invite User";
        } else {
            _SettingsInterface.data.userData = user;
            _SettingsInterface.modal.name = "EditUserModal";
            _SettingsInterface.modal.title = "Edit User";
        }

        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
    }

    saveUser = async (modalName) => {
        
        if (modalName == "EditUserModal" || modalName == "inviteUserModal") {
            const _SettingsInterface = get(SettingsInterface);
            _SettingsInterface.data.userData.status = modalName == "EditUserModal" ? 3 : 2; 
            if (modalName == "inviteUserModal") _SettingsInterface.data.userData.id = -1;
			
            let userData = _SettingsInterface.data.userData;
            let userAuth = _SettingsInterface.data.userData.authentication ? _SettingsInterface.data.userData.authentication : {};
            
            const response = await fetch.POSTJSON("SaveUser", { user: userData, authentication: userAuth });
            if (response.ok) {
                let res = await response.json();
                console.log(res)

                if (!res.authentication.success) {
                    _SettingsInterface.data.userData.authentication = res.authentication;
                    _SettingsInterface.states.authenticate = true;
                } else {
                    _SettingsInterface.data.userData.authentication = undefined;
                    _SettingsInterface.states.authenticate = false;
                    _SettingsInterface.modal = clone(SettingsMethods.modal);
                    this.getUsers();
                }
                
                updateStore.store = SettingsInterface;
                updateStore.value = _SettingsInterface;
                updateStore.update();
            }
        }
    }

    modalClose = () => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.modal = clone(SettingsMethods.modal);

        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
    }

    updateUser = async (userData) => {
        console.log(userData)
        userData.status = 3;

        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON("SaveUser", {user: userData, authentication: {} })
        if(response.ok) {
            let res = await response.json();
            console.log(res.authentication.success);
            
            if(!res.authentication.success) {
                return await res;
            } else {
            // updateStore.store = SettingsInterface;
            // updateStore.value = _SettingsInterface;
            // updateStore.update();
            }
        }
        // console.log(response)
    }

    emailInvite = async (userID) => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON("sendInvite", userID);
        if(response.ok) {
        _SettingsInterface.states.emailInvite = true; 
        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
        // no need to return anything, just update the store and show a modal
        }
    }

    removeInvite = async (user, authentication?) => {
        user.status = 4; // for delete
        user.inviteID = user.id;
        delete user.id;

        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON("SaveUser", {user, authentication });
        if(response.ok) {
        let res = await response.json();
        // have issue for validating token and return them.
        if(!res.authentication.success) {
            return await res;
        } else {
            _SettingsInterface.states.userRemoved = true;
            updateStore.store = SettingsInterface;
            updateStore.value = _SettingsInterface;
            updateStore.update();
        }
        }
    }

    reset2FA = async () => {
		const _SettingsInterface = get(SettingsInterface);
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
            
        const response = await fetch.POSTJSON("reset2fa", {userID: "-1", authentication: userAuth })
        if(response.ok) {
			let res = await response.json();
			
			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;
				
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
			}
			_updateStore(_SettingsInterface);

        	// return res;
        }

    }

    changePassword = async (newPassObj) => {
        console.log(newPassObj);
        
        const response = await fetch.POSTJSON("changePassword", newPassObj)
        if(response.ok) {
        let res = await response.json();
        console.log(res)
        return res;
        }
    }

    changePin = async (newPinObj) => {
        console.log(newPinObj);
        
        const response = await fetch.POSTJSON("resetPin", newPinObj)
        if(response.ok) {
        let res = await response.json();
        return res;
        }
    }

    resetQuestions = async () => {
		const _SettingsInterface = get(SettingsInterface);
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		const response = await fetch.POSTJSON("resetQuestions", {userID: -1, authentication: userAuth})
		if(response.ok) {
			let res = await response.json();
			
			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
			}
			_updateStore(_SettingsInterface);

        	// return res;
        }
		
        // const response = await fetch.POSTJSON("resetQuestions", {userID: -1, authentication: {}})
        // if(response.ok) {
		// 	let res = await response.json();
		// 	console.log(res)
		// 	return res;
        // }else{
        // 	return await response.json();
        // }

    }
    
    inviteUser = async (userData) => {
        delete userData.id;
        userData.status = '2'; // status for new added user
        userData.InviteID = '-1'; // for new added user

        console.log({user: userData, authentication: {} })
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON("saveUser", {user: userData, authentication: {} })

        if(response.ok) {
        _SettingsInterface.states.userInvite = true;
        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
        }
    }

    invalidateDevice = async () => {
        const response = await fetch.POSTJSON("usersInvalidateDevice", {})
        if(response.ok) {
        let res = await response.json();
        console.log(res)
        }    
    }

    getUserProfiles = async (user) => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POST("getUserProfiles", user.id )
        if(response.ok) {
			let res = await response.json();
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = 'RestrictPayeesModal';
			_SettingsInterface.modal.title = `Restrict Payees for ${user.username}`;
			_SettingsInterface.data.profiles = res;

			updateStore.store = SettingsInterface;
			updateStore.value = _SettingsInterface;
			updateStore.update();
        }
    }

    saveUserProfiles = async (userID, ids) => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POST("saveUserProfiles", {userID, ids})
        if(response.ok) {
        _SettingsInterface.states.payeesRestrict = true;

        updateStore.store = SettingsInterface;
        updateStore.value = _SettingsInterface;
        updateStore.update();
        }
    }

}

export class Approvals {

  getRulesData = async () => {
    const response = await fetch.POSTJSON("usersTransactionApprovalRules", {})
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

export class Billing {
  getTransactionFees = async () => {
    
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getTransactionFees")

    if(response.ok) {
      let res = await response.json();
      _SettingsInterface.data.transactionFees = res.terms;
      _SettingsInterface.data.transactions = res.transactions;
      updateStore.store = SettingsInterface;
      updateStore.value = _SettingsInterface;
      updateStore.update();
    }
    
  }

  saveReplenishAmount = async (amount) => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("saveReplenishAmount", {newAmount: amount})

    if(response.ok) {
      let res = await response;
      _SettingsInterface.states.saveReplenish = true;
      updateStore.store = SettingsInterface;
      updateStore.value = _SettingsInterface;
      updateStore.update();
    }

  }

  saveReplenishFeeAmount = async (amount) => {
	const _SettingsInterface = get(SettingsInterface);
	const response = await fetch.POST("replenishFeeAccount", {replenishAmount: amount})

	if(response.ok) {
	  let res = await response.json();
	  _SettingsInterface.states.saveReplenish = true;
	  updateStore.store = SettingsInterface;
	  updateStore.value = _SettingsInterface;
	  updateStore.update();
	}

  }

}
