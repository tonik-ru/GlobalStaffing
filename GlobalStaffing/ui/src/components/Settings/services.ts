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
        customer: undefined,
        activities: [],
        transactionFees: [],
        transactions: [],
        profiles: [],
        notifications: undefined,
        lookup: undefined,
		passwordObj: {
			passwordOld: '',
			passwordNew: '',
			confirmPassword: '',
			forceReset: false,
			authentication: {},
		}
    },
    modal: {
        open: false,
		error: false,
        name: "",
        title: "",
		text: "",
		type: "",
    },
  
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
	  
    }
  }

  getEventLog = async () => {
    const _SettingsInterface = get(SettingsInterface);

    const response = await fetch.POSTJSON("getEventLog", {});
    if(response.ok){
      	let res =  await response.json();
      	_SettingsInterface.data.activities = res;
		_updateStore(_SettingsInterface);
		
    }

  }

  getDevices = async () => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getDevices");

    if(response.ok){
      	let res =  await response.json();
      	_SettingsInterface.data.devices = res.reverse(); // reverse for newest first
		_updateStore(_SettingsInterface);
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

	const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("usersInvalidateDevice", {ids: device.id });
    if(response.ok){
    //   let res =  await response;
		_SettingsInterface.states.deviceInvalidated = true;
		_updateStore(_SettingsInterface);
    }

  }

  getNotifications = async () => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getNotifications");
    if(response.ok){
      let res =  await response.json();
      _SettingsInterface.data.notifications = res;
	  _updateStore(_SettingsInterface);

    }
  }

  saveNotifications = async () => {
    
  	const _SettingsInterface = get(SettingsInterface);
  	let notification = _SettingsInterface.data.notifications ? _SettingsInterface.data.notifications : {};
  	let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

	  //TODO: don't submit if authentication (twoFA, pin, email etc) has no value
    const response = await fetch.POSTJSON("saveNotifications", {notification, authentication: userAuth } );

    if(response.ok){
		let res = await response.json();
		console.log(res)

		if (res.authentication && !res.authentication.success) {
			_SettingsInterface.data.authentication = res.authentication;
			_SettingsInterface.states.authenticate = true;
			console.log("whats going on")
		} else {
			// success here
			_SettingsInterface.data.authentication = undefined;
			_SettingsInterface.states.authenticate = false;
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.text = "Notification settings saved successfully";
			_SettingsInterface.modal.type = "success";

		}
	}else{
		let res = await response.json();
      _SettingsInterface.modal.text = res.errors[0].Value;
      _SettingsInterface.modal.type = 'error';
	  _SettingsInterface.modal.open = true;
	}
	_updateStore(_SettingsInterface);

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
	  _updateStore(_SettingsInterface);
	  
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
    _updateStore(_SettingsInterface);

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

	modalClose = () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.modal = clone(SettingsMethods.modal);
		_updateStore(_SettingsInterface);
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
			_updateStore(_SettingsInterface);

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
		_updateStore(_SettingsInterface);

    }

    saveUser = async (modalName) => {
		const _SettingsInterface = get(SettingsInterface);

		if (modalName == "EditUserModal" || modalName == "inviteUserModal") {
   
            _SettingsInterface.data.userData.status = modalName == "EditUserModal" ? 3 : 2; 
            if (modalName == "inviteUserModal") _SettingsInterface.data.userData.id = -1;
			
            let userData = _SettingsInterface.data.userData;
            let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
            
            const response = await fetch.POSTJSON("SaveUser", { user: userData, authentication: userAuth });
            if (response.ok) {
                let res = await response.json();

                if (res.authentication && !res.authentication.success) {
                    _SettingsInterface.data.authentication = res.authentication;
                    _SettingsInterface.states.authenticate = true;
                } else {
                    _SettingsInterface.data.authentication = undefined;
                    _SettingsInterface.states.authenticate = false;
                    _SettingsInterface.modal = clone(SettingsMethods.modal);
					_SettingsInterface.states.saveSuccess = true;
                    this.getUsers();
                }
                _updateStore(_SettingsInterface);
            }

        }
		if(modalName == 'Reset2FA'){
			this.reset2FA(_SettingsInterface.data.userData);
		}
		if(modalName == 'RemoveInvite'){
			this.removeInvite();
		}
		if(modalName == 'RestrictPayeesModal'){
			let ids;
			ids = _SettingsInterface.data.profiles.filter(item => item.selected == true );
			ids = ids.map(item => item.id).toString();
			this.saveUserProfiles(ids);
		}
		if(modalName == 'PasswordChangeModal'){
			this.changePassword();
		}
    }

    modalClose = (auth) => {
		const _SettingsInterface = get(SettingsInterface);
		if(auth){			
			_SettingsInterface.states.authenticate = false;	
			_SettingsInterface.data.authentication = clone(SettingsMethods.data.authentication);
			
		}else{
			_SettingsInterface.modal = clone(SettingsMethods.modal);
		}
		_updateStore(_SettingsInterface);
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
		_updateStore(_SettingsInterface);
		
        // no need to return anything, just update the store and show a modal
        }
    }

    removeInvite = async (user?) => {
        const _SettingsInterface = get(SettingsInterface);
		let _user; // for later use on authentication

		if(user){
			user.status = 4; // for delete
			user.inviteID = user.id;
			delete user.id;
			_SettingsInterface.data.userData = user;
			_user = user;
		}else{
			_user = _SettingsInterface.data.userData;
		}

		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		const response = await fetch.POSTJSON("SaveUser", {user: _user, authentication: userAuth });
		if(response.ok) {
			let res = await response.json();
			if(!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.name = "RemoveInvite";
			} else {				
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.states.userRemoved = true;
				_SettingsInterface.states.saveSuccess = true;
			}
			_updateStore(_SettingsInterface);
		}
		
    }

    reset2FA = async (user?) => {
		const _SettingsInterface = get(SettingsInterface);
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		let id = user ? user.id : '-1';

		if(user && user.id){
			_SettingsInterface.data.userData = user;
		}

        const response = await fetch.POSTJSON("reset2fa", {userID: id, authentication: userAuth })
        if(response.ok) {
			let res = await response.json();
			
			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.open = true;				
				_SettingsInterface.modal.name = 'Reset2FA' 
				
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.states.saveSuccess = true;
				
			}
			_updateStore(_SettingsInterface);

        	// return res;
        }

    }

    changePassword = async (openModal = false) => {
		
		// console.log(newPassObj);
		const _SettingsInterface = get(SettingsInterface);
		if(openModal){
				_SettingsInterface.modal.name = 'PasswordChangeModal';
				_SettingsInterface.modal.title = 'Change Password';
				_SettingsInterface.modal.open = true;

				_updateStore(_SettingsInterface);
				return;
		}
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		// newPassObj.authentication = userAuth;
		_SettingsInterface.data.passwordObj.authentication = userAuth;

        const response = await fetch.POSTJSON("changePassword", _SettingsInterface.data.passwordObj)
        if(response.ok) {
			let res = await response.json();

			if (!res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				// _SettingsInterface.modal.open = true;
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
			}

        }else {
			let res = await response.json();
			_SettingsInterface.modal.text = res.errors[0].Value;
			_SettingsInterface.modal.type = 'error';
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.error = true;
		}
		
		_updateStore(_SettingsInterface);
    }

    changePin = async (newPinObj) => {
        console.log(newPinObj);
		const _SettingsInterface = get(SettingsInterface);
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		newPinObj.authentication = userAuth;

        const response = await fetch.POSTJSON("resetPin", newPinObj)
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

    }
    
    getUserProfiles = async (user) => {
        const _SettingsInterface = get(SettingsInterface);

		_SettingsInterface.data.userData = user;

        const response = await fetch.POST("getUserProfiles", user.id )
        if(response.ok) {
			let res = await response.json();
			_SettingsInterface.modal.open = true;
			_SettingsInterface.modal.name = 'RestrictPayeesModal';
			_SettingsInterface.modal.title = `Restrict Payees for ${user.username}`;
			_SettingsInterface.data.profiles = res;

			_updateStore(_SettingsInterface);
        }
    }

    saveUserProfiles = async (ids) => {
        const _SettingsInterface = get(SettingsInterface);
		let userID = _SettingsInterface.data.userData.id;

        const response = await fetch.POST("saveUserProfiles", {userID, ids})
        if(response.ok) {
			_SettingsInterface.states.payeesRestrict = true;
			_updateStore(_SettingsInterface);
        }
		console.log(ids);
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
	  _updateStore(_SettingsInterface);
    }
    
  }

  saveReplenishAmount = async (amount) => {
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("saveReplenishAmount", {newAmount: amount})

    if(response.ok) {
      let res = await response;
      _SettingsInterface.states.saveReplenish = true;
	  _updateStore(_SettingsInterface);
    }

  }

  saveReplenishFeeAmount = async () => {
	const _SettingsInterface = get(SettingsInterface);
	let replenishAmount = _SettingsInterface.data.customer.feeReplenishAmount;
	const response = await fetch.POST("replenishFeeAccount", {replenishAmount})

	if(response.ok) {
	//   let res = await response.json();
	  _SettingsInterface.states.saveReplenish = true;
	  _updateStore(_SettingsInterface);
	}

  }

}
