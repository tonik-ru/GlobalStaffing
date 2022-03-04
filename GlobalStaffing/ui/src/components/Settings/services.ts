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
		approvalSaved: false,
		approvalForm: false,
		approvalEdit: false,
		saveMerchantSettings: false,
		removeQB: false,
  },
  objects: {
      	qburl: null,
		approval: null,
  },
  data: {
        devices: [],
        users: {
            users: [],
            invites: []
        },
        userData : undefined,
		loggedUser: undefined,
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
		},
		approvalRules: undefined,
		gateway: undefined,
		singleTransaction: undefined,
    },
    modal: {
        open: false,
		error: false,
        name: "",
        title: "",
		text: "",
		type: "",
		ask: false,
		onSubmit: null,
    },
  
}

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
	  _SettingsInterface.data.loggedUser = res.user;

	  console.log(res.customer)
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
  saveCustomer = async (store_data = false, customer?, history?) => {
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

      _SettingsInterface.states.saveSuccess = true && !history;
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

  remvoveQB = async () => {
	const _SettingsInterface = get(SettingsInterface);
	const response = await fetch.POST("delinkQB");

	if(response.ok){
		// let res =  await response.json();
		_SettingsInterface.states.removeQB = true;
		_updateStore(_SettingsInterface); 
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
		// handling other modals api calls those are coming from Users
		if(modalName == 'Reset2FA'){
			this.reset2FA(_SettingsInterface.data.userData);
		}
		// if(modalName == 'RemoveInvite'){
		// 	this.removeInvite();
		// }
		if(modalName == 'RestrictPayeesModal'){
			let ids;
			ids = _SettingsInterface.data.profiles.filter(item => item.selected == true );
			ids = ids.map(item => item.id)
			this.saveUserProfiles(ids);
		}
		if(modalName == 'PasswordChangeModal'){
			this.changePassword();
		}
    }
	
	saveEmailSecret = async () => {
		const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.loggedUser.status = 3;
		const response = await fetch.POSTJSON("saveEmailSecurityCode", { emailCode: _SettingsInterface.data.loggedUser.emailCode, authentication: _SettingsInterface.data.authentication });
		if (response.ok) {
			let res = await response.json();

			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
				_SettingsInterface.modal.name = 'Verification';
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				_SettingsInterface.states.saveSuccess = true;
			}
			_updateStore(_SettingsInterface);
		}
	}

	removeUser = async (user?, removeAll = false) => {
		const _SettingsInterface = get(SettingsInterface);
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
		let _user;

		if(user){
			_user = user;
			_SettingsInterface.data.userData = user;
		}else{
			_user = _SettingsInterface.data.userData;
		}
		_user.status = 4;
		if(removeAll) _user.deleteAll = true;

		if(!_SettingsInterface.modal.ask){
			_SettingsInterface.modal.ask = true;
			_SettingsInterface.modal.title = 'Remove User';
			_SettingsInterface.modal.text = 'Are you sure you want to remove your account?';
			_SettingsInterface.modal.onSubmit = () => this.removeUser();
			_updateStore(_SettingsInterface);
			return;
		}else{
			// make hide of ask modal
			_SettingsInterface.modal.ask = false;
		}

		const response = await fetch.POSTJSON("saveUser", {user: _user, authentication: userAuth});
		if(response.ok){
			let res = await response.json();
			
			if (res.authentication && !res.authentication.success) {
				_SettingsInterface.data.authentication = res.authentication;
				_SettingsInterface.states.authenticate = true;
			} else {
				_SettingsInterface.data.authentication = undefined;
				_SettingsInterface.states.authenticate = false;
				_SettingsInterface.modal = clone(SettingsMethods.modal);
				this.getUsers();
			}
			_updateStore(_SettingsInterface);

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

		if(!_SettingsInterface.modal.ask){
			_SettingsInterface.modal.ask = true;
			_SettingsInterface.modal.title = 'Remove User';
			_SettingsInterface.modal.text = 'Are you sure you want to remove this user?';
			_SettingsInterface.modal.onSubmit = () => this.removeInvite();
			_updateStore(_SettingsInterface);
			return;
		}else{
			// make hide of ask modal
			_SettingsInterface.modal.ask = false;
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
				this.getUsers();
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
		const _SettingsInterface = get(SettingsInterface);
		if(openModal){
				_SettingsInterface.modal.name = 'PasswordChangeModal';
				_SettingsInterface.modal.title = 'Change Password';
				_SettingsInterface.modal.open = true;

				_updateStore(_SettingsInterface);
				return;
		}
		let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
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
        }

    }
    
    getUserProfiles = async (user) => {
        const _SettingsInterface = get(SettingsInterface);
		_SettingsInterface.data.userData = user;

		const response = await fetch.POSTJSON("getUserProfiles", user.id )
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

        const response = await fetch.POSTJSON("saveUserProfiles", {userID, ids})
        if(response.ok) {
			_SettingsInterface.states.payeesRestrict = true;
			_updateStore(_SettingsInterface);
        }
		console.log(ids);
    }

}

export class Approvals {

  getRulesData = async () => {
	const _SettingsInterface = get(SettingsInterface);

    // const response = await fetch.POSTJSON("usersTransactionApprovalRules", {})
    const response = await fetch.POST("getApprovalRules", {})
    if(response.ok) {
		let res = await response.json();
		_SettingsInterface.data.approvalRules = res;
		_updateStore(_SettingsInterface);
    }

  }

	editApproval = (approval={}) => {
		
		const _SettingsInterface = get(SettingsInterface);
		if(Object.keys(approval).length !== 0){
			_SettingsInterface.states.approvalEdit = true;
			_SettingsInterface.objects.approval = approval;	
		}else{
			_SettingsInterface.objects.approval = {
				ToType: 0,
				DayInterval: 1,
				AmountFiat: 0
			};
		}

        _SettingsInterface.states.approvalForm = true;

		_updateStore(_SettingsInterface);
	}

	saveRulesData = async () => {

		const _SettingsInterface = get(SettingsInterface);
		if(_SettingsInterface.objects.approval.ID > 0){
			_SettingsInterface.objects.approval.status = 3; // updated status
		}else{
			_SettingsInterface.objects.approval.ID = 0;
			_SettingsInterface.objects.approval.status = 2; // new added status
		}
		// required to parse due to text type
		if(typeof _SettingsInterface.objects.approval.AmountFiat == 'string'){
			_SettingsInterface.objects.approval.AmountFiat = parseFloat(_SettingsInterface.objects.approval.AmountFiat.replace('$', ''));
		}
		// _SettingsInterface.objects.approval.AmountFiat = parseFloat(_SettingsInterface.objects.approval.AmountFiat.replace('$', ''));

		const response = await fetch.POST("saveApprovalRules", _SettingsInterface.objects.approval )
		if(response.ok) {
			let res = await response.json();
			_SettingsInterface.states.approvalSaved = true;
		//   _SettingsInterface.data.approvalRules = res;
		  	_updateStore(_SettingsInterface);	
			this.getRulesData();
		}	
	}

}

export class Billing {
  getTransactionFees = async () => {
    
    const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getTransactionFees")

    if(response.ok) {
    //   let res = await response.json();
	let res = {"transactions":[{"amount":-12.6100,"type":"Transfer","name":"To","description":"Savings","transAmount":500000.0,"createDate":"2022-02-08T08:48:32.79"},{"amount":79.6200,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2022-02-07T18:43:41.39"},{"amount":-18.3300,"type":"Transfer","name":"To","description":"Primary","transAmount":451000.0,"createDate":"2022-02-07T18:47:30.24"},{"amount":-10.7800,"type":"Transfer","name":"To","description":"Savings","transAmount":100000.0,"createDate":"2022-02-05T12:46:39.793"},{"amount":-14.4000,"type":"Transfer","name":"To","description":"Savings","transAmount":71000.0,"createDate":"2022-02-05T12:46:39.5"},{"amount":-21.2400,"type":"Transfer","name":"To","description":"Savings","transAmount":280000.0,"createDate":"2022-02-04T11:39:56.467"},{"amount":91.2700,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2022-01-23T23:09:25.283"},{"amount":-27.5800,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":5000.0,"createDate":"2022-01-23T23:14:47.823"},{"amount":-48.0900,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":3000.0,"createDate":"2022-01-09T10:32:27.78"},{"amount":84.2200,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2022-01-08T17:49:00.47"},{"amount":-47.9800,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":5000.0,"createDate":"2022-01-09T10:12:15.18"},{"amount":-57.3300,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":5000.0,"createDate":"2021-11-26T11:36:17.15"},{"amount":119.1700,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-11-26T09:52:24.607"},{"amount":-57.3200,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":3000.0,"createDate":"2021-11-26T11:36:16.307"},{"amount":-81.5000,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":5000.0,"createDate":"2021-11-10T21:30:33.49"},{"amount":113.0700,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-11-08T11:25:07.663"},{"amount":-98.5900,"type":"Vendor ( jeu0 )","name":"Brighton","description":"","transAmount":60290.0,"createDate":"2021-11-08T12:08:19.41"},{"amount":130.9800,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-10-31T19:43:23.873"},{"amount":-59.3000,"type":"Vendor ( ac94 )","name":"edsosh","description":"","transAmount":770.0,"createDate":"2021-10-31T19:52:51.747"},{"amount":-31.1800,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":2500.0,"createDate":"2021-10-18T21:44:08.25"},{"amount":-46.5500,"type":"Vendor","name":"Marek","description":"","transAmount":5005.0,"createDate":"2021-10-19T14:14:41.28"},{"amount":116.1500,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-10-15T02:09:48.667"},{"amount":-55.7000,"type":"Vendor","name":"Gimi Construction LLC","description":"","transAmount":12305.0,"createDate":"2021-10-18T10:33:44.49"},{"amount":-43.4500,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":2000.0,"createDate":"2021-09-15T11:14:27.983"},{"amount":107.7300,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-09-02T01:10:10.33"},{"amount":-36.2000,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":1000.0,"createDate":"2021-09-02T01:13:40.93"},{"amount":-79.4700,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":6000.0,"createDate":"2021-09-02T01:06:35.223"},{"amount":46.0200,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-08-21T23:42:11.493"},{"amount":-46.1000,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":5000.0,"createDate":"2021-08-20T12:44:48.94"},{"amount":27.9066,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-07-13T23:09:17.67"},{"amount":-12.4000,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":2000.0,"createDate":"2021-07-12T23:07:46.36"},{"amount":-13.5200,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":7000.0,"createDate":"2021-07-12T23:07:45.18"},{"amount":109.6500,"type":"Credit","name":"Fee Replenishment","description":null,"transAmount":0.0,"createDate":"2021-06-15T11:23:45.71"},{"amount":-14.8600,"type":"Vendor","name":"Gift Card Amazon.com","description":"","transAmount":2000.0,"createDate":"2021-06-15T11:28:13.38"},{"amount":-9.9200,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":4000.0,"createDate":"2021-06-13T16:33:43.33"},{"amount":-5.3800,"type":"Vendor ( ec7A )","name":"CB","description":"","transAmount":6000.0,"createDate":"2021-06-01T12:24:10.19"},{"amount":-10.8700,"type":"Vendor","name":"Gift Card Amazon.com","description":"","transAmount":2000.0,"createDate":"2021-05-27T00:40:25.2"},{"amount":-30.0800,"type":"Vendor","name":"BitPay Debit MasterCard (1474)","description":"","transAmount":6000.0,"createDate":"2021-05-21T15:18:07.353"},{"amount":-33.3700,"type":"Vendor","name":"BitPay Debit Zlata MC 2 (6722)","description":"","transAmount":3000.0,"createDate":"2021-05-21T15:17:33.23"},{"amount":-42.3800,"type":"Vendor","name":"Gift Card Amazon.com","description":"","transAmount":2000.0,"createDate":"2021-05-14T07:08:53.923"}],"terms":[{"ID":"Base Transaction Fee","Value":"0%","Selected":false},{"ID":"Wallet To Wallet in same currency","Value":"Blockchain cost with cap of $0.50","Selected":false},{"ID":"Other Exchange Operations","Value":"Blockchain cost with cap of $0.50","Selected":false},{"ID":"Anonymous","Value":"Blockchain cost with minimum of $3.00 and capped at $10.00","Selected":false},{"ID":"Debit / Gift Cards","Value":"Blockchain cost","Selected":false},{"ID":"FIAT Withdrawal Coinbase","Value":"$1.00 per transaction","Selected":false},{"ID":"FIAT Withdrawal SendWyre (USD)","Value":"0.3% from transaction amount with minimum of $2.00 and capped at $30.00","Selected":false},{"ID":"FIAT Withdrawal SendWyre (USD)","Value":"1% from transaction amount with minimum of $2.00","Selected":false}],"feeReplenishAmount":50.0};
	  _SettingsInterface.data.transactionFees = res.terms;
      _SettingsInterface.data.transactions = res.transactions;
	  _updateStore(_SettingsInterface);
    }
    
  }

  getTransactionFeeDetails = async (id) => {
	const _SettingsInterface = get(SettingsInterface);
    const response = await fetch.POST("getTransactionFees", id);

    if(response.ok) {
      let res = await response.json();
      _SettingsInterface.data.singleTransaction = res;
	  _updateStore(_SettingsInterface);
    }
	  	
  }

  openModal = (modalName) => {
    const _SettingsInterface = get(SettingsInterface);
	if(modalName){
		_SettingsInterface.modal.open = true;
		_SettingsInterface.modal.name = modalName;
		_updateStore(_SettingsInterface);
	}

  }
  saveReplenishAmount = async () => {
    const _SettingsInterface = get(SettingsInterface);
	let replenishAmount = _SettingsInterface.data.customer.feeReplenishAmount;
    const response = await fetch.POST("saveReplenishAmount", {newAmount: replenishAmount})

    if(response.ok) {
      let res = await response;
      _SettingsInterface.states.saveReplenish = true;
	  _updateStore(_SettingsInterface);
    }

  }

  saveReplenishFeeAmount = async (amount) => {
	const _SettingsInterface = get(SettingsInterface);

	const response = await fetch.POSTJSON("replenishFeeAccount", amount)

	if(response.ok) {
	//   let res = await response.json();
	  _SettingsInterface.states.saveReplenish = true;
	  _updateStore(_SettingsInterface);
	}

  }

  getMerchantSettings = async () => {
	const _SettingsInterface = get(SettingsInterface);
	const response = await fetch.POST("getMerchantSettings");

	if(response.ok) {
	  let res = await response.json();
	  console.log(res);
	  _SettingsInterface.data.gateway = res.Settings;
	  _updateStore(_SettingsInterface);
	}
  }

  saveMerchantSettings = async () => {
	const _SettingsInterface = get(SettingsInterface);
	const response = await fetch.POSTJSON("saveMerchantSettings", _SettingsInterface.data.gateway);

	if(response.ok) {
	  _SettingsInterface.states.saveMerchantSettings = true;
	  _updateStore(_SettingsInterface);
	}
  }

  generateMerchantAPI = async () => {
	const _SettingsInterface = get(SettingsInterface);
	const response = await fetch.POSTJSON("generateMerchantAPI", {Authentication: {}});

	if(response.ok) {
	  let res = await response.json();

	//   _updateStore(_SettingsInterface);
	}
  }

}
