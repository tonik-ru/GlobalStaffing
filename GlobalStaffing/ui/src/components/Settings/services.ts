import { writable, get } from 'svelte/store';
import clone from 'just-clone';
import fetch from '../../services/utilities/fetch';
import { UpdateStore } from '../../services/utilities/stores';
import { Fullpageloader } from '../../services/loaders';
import { userLogoff } from '../Login/services';

const updateStore = new UpdateStore();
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
            invites: [],
        },
        userData: undefined,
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
        pinObj: {
            pinOld: null,
            pinNew: null,
            pinConfirm: null,
            authentication: {},
        },
        approvalRules: undefined,
        gateway: undefined,
        singleTransaction: undefined,
        transactionID: undefined,
    },
    modal: {
        open: false,
        error: false,
        name: '',
        title: '',
        text: '',
        type: '',
        ask: false,
        onSubmit: null,
    },
};

export const SettingsInterface = writable(clone(SettingsMethods));

const _updateStore = (value) => {
    updateStore.store = SettingsInterface; // as our store same for this service
    updateStore.value = value;
    updateStore.update();
};

export class Settings {
    getSettingsData = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON('getSettingsData', {});

        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.customer = res.customer;
            _SettingsInterface.data.loggedUser = res.user;

            console.log(res.customer);
            _updateStore(_SettingsInterface);
        }
    };

    getEventLog = async () => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON('getEventLog', {});
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.activities = res;
            _updateStore(_SettingsInterface);
        }
    };

    getDevices = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('getDevices');

        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.devices = res.reverse(); // reverse for newest first
            _updateStore(_SettingsInterface);
        }
    };

    saveDevices = async (device) => {
        const response = await fetch.POST('saveDevices', { ids: device.id, name: device.deviceName });
        if (response.ok) {
            let res = await response;
            // it has no response
        }
    };

    invalidateDevice = async (device) => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('usersInvalidateDevice', { ids: device.id });
        if (response.ok) {
            //   let res =  await response;
            _SettingsInterface.states.deviceInvalidated = true;
            _updateStore(_SettingsInterface);
        }
    };

    getNotifications = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('getNotifications');
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.notifications = res;
            _updateStore(_SettingsInterface);
        }
    };

    saveNotifications = async () => {
        const _SettingsInterface = get(SettingsInterface);
        let notification = _SettingsInterface.data.notifications ? _SettingsInterface.data.notifications : {};
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

        //TODO: don't submit if authentication (twoFA, pin, email etc) has no value
        const response = await fetch.POSTJSON('saveNotifications', { notification, authentication: userAuth });

        if (response.ok) {
            let res = await response.json();
            console.log(res);

            if (res.authentication && !res.authentication.success) {
                _SettingsInterface.data.authentication = res.authentication;
                _SettingsInterface.states.authenticate = true;
                console.log('whats going on');
            } else {
                // success here
                _SettingsInterface.data.authentication = undefined;
                _SettingsInterface.states.authenticate = false;
                _SettingsInterface.modal.open = true;
                _SettingsInterface.modal.text = 'Notification settings saved successfully';
                _SettingsInterface.modal.type = 'success';
            }
        } else {
            let res = await response.json();
            _SettingsInterface.modal.text = res.errors[0].Value;
            _SettingsInterface.modal.type = 'error';
            _SettingsInterface.modal.open = true;
        }
        _updateStore(_SettingsInterface);
    };

    /*
     * sometimes we need to use the store value
     * so we can pass only true to use alreayd binded value
     * like this saveCustomer(true)
     * and for passing customer object saveCustomer(false, customer)
     */
    saveCustomer = async (store_data = false, customer?, history?) => {
        const _SettingsInterface = get(SettingsInterface);
        if (store_data) {
            customer = _SettingsInterface.data.customer;
        }

        const response = await fetch.POSTJSON('saveCustomer', { customer: customer });
        if (response.ok) {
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
    };

    resetQBCache = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('resetQbCache');
        if (response.ok) {
            _SettingsInterface.states.resetQbCache = true;
            _updateStore(_SettingsInterface);
        }
    };

    getLookupData = async () => {
        const _SettingsInterface = get(SettingsInterface);
        let customer = _SettingsInterface.data.customer; // needed for getting QB url
        const response = await fetch.POST('settingsGetLookupData');
        const QBresponse = await fetch.POSTJSON('saveCustomer', { getQBurl: true, customer });

        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.lookup = res;
        }

        if (QBresponse.ok) {
            let res = await QBresponse.json();
            console.log(res);
            _SettingsInterface.objects.qburl = res;
        }
        _updateStore(_SettingsInterface);
    };

    addQBCategory = async (category) => {
        let catObj = {
            categoryType: 4,
            accountType: 10,
            privateCategory: true,
            publicCategory: false,
            name: category,
        };

        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON('newQBcategory', catObj);

        if (response.ok) {
            let res = await response.json();
            // _SettingsInterface.data.transactionFees = res;
            // updateStore.store = SettingsInterface;
            // updateStore.value = _SettingsInterface;
            console.log(res);
        }
    };

    remvoveQB = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('delinkQB');

        if (response.ok) {
            // let res =  await response.json();
            _SettingsInterface.states.removeQB = true;
            _updateStore(_SettingsInterface);
        }
    };

    modalClose = () => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.modal = clone(SettingsMethods.modal);
        _SettingsInterface.states.authenticate = false;
        _SettingsInterface.data.authentication = clone(SettingsMethods.data.authentication);

        _updateStore(_SettingsInterface);
    };
}

export class UserSettings {
    getUsers = async () => {
        Fullpageloader();
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON('getUsers', { users: true, invites: true });
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.users = res;
            _updateStore(_SettingsInterface);
        }
    };

    openUser = (type, user?) => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.modal.open = true;
        if (type == 1) {
            _SettingsInterface.data.userData = {};
            _SettingsInterface.modal.name = 'inviteUserModal';
            _SettingsInterface.modal.title = 'Invite User';
        } else {
            _SettingsInterface.data.userData = user;
            _SettingsInterface.modal.name = 'EditUserModal';
            _SettingsInterface.modal.title = 'Edit User';
        }
        _updateStore(_SettingsInterface);
    };

    saveUser = async (modalName) => {
        const _SettingsInterface = get(SettingsInterface);

        if (modalName == 'EditUserModal' || modalName == 'inviteUserModal') {
            _SettingsInterface.data.userData.status = modalName == 'EditUserModal' ? 3 : 2;
            if (modalName == 'inviteUserModal') _SettingsInterface.data.userData.id = -1;

            let userData = _SettingsInterface.data.userData;
            let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

            const response = await fetch.POSTJSON('SaveUser', { user: userData, authentication: userAuth });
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
        if (modalName == 'Reset2FA') {
            this.reset2FA(_SettingsInterface.data.userData);
        }
        if (modalName == 'RemoveInvite') {
            this.removeInvite();
        }
        if (modalName == 'RemoveUser') {
            this.removeUser();
        }
        if (modalName == 'RestrictPayeesModal') {
            let ids;
            ids = _SettingsInterface.data.profiles.filter((item) => item.selected == true);
            ids = ids.map((item) => item.id);
            this.saveUserProfiles(ids);
        }
        if (modalName == 'PasswordChangeModal') {
            this.changePassword();
        }
    };

    saveEmailSecret = async () => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.data.loggedUser.status = 3;
        const response = await fetch.POSTJSON('saveEmailSecurityCode', {
            emailCode: _SettingsInterface.data.loggedUser.emailCode,
            authentication: _SettingsInterface.data.authentication,
        });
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
    };

    removeUser = async (user?, removeAll = false, askModal = false) => {
        const _SettingsInterface = get(SettingsInterface);
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
        let _user;

        if (user) {
            _user = user;
            _SettingsInterface.data.userData = user;
        } else {
            _user = _SettingsInterface.data.userData;
        }
        _user.status = 4;
        if (removeAll) _user.deleteAll = true;

        if (askModal) {
            _SettingsInterface.modal.ask = true;
            _SettingsInterface.modal.title = 'Remove User';
            _SettingsInterface.modal.name = 'RemoveUser';
            _SettingsInterface.modal.text = 'Are you sure you want to remove your account?';
            _SettingsInterface.modal.onSubmit = () => this.removeUser(user, removeAll);
            _updateStore(_SettingsInterface);
            return;
        } else {
            _SettingsInterface.modal.ask = false;
        }

        const response = await fetch.POSTJSON('saveUser', { user: _user, authentication: userAuth });
        if (response.ok) {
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
    };

    modalClose = (auth) => {
        const _SettingsInterface = get(SettingsInterface);
        if (auth) {
            _SettingsInterface.states.authenticate = false;
            _SettingsInterface.data.authentication = clone(SettingsMethods.data.authentication);
        } else {
            _SettingsInterface.modal = clone(SettingsMethods.modal);
            _SettingsInterface.data.passwordObj = clone(SettingsMethods.data.passwordObj);
        }
        _updateStore(_SettingsInterface);
    };

    emailInvite = async (userID) => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON('sendInvite', userID);
        if (response.ok) {
            _SettingsInterface.states.emailInvite = true;
            _updateStore(_SettingsInterface);

            // no need to return anything, just update the store and show a modal
        }
    };

    removeInvite = async (user?, askModal = false) => {
        const _SettingsInterface = get(SettingsInterface);
        let _user; // for later use on authentication

        if (user) {
            user.status = 4; // for delete
            user.inviteID = user.id;
            delete user.id;
            _SettingsInterface.data.userData = user;
            _user = user;
        } else {
            _user = _SettingsInterface.data.userData;
        }

        if (askModal) {
            _SettingsInterface.modal.ask = true;
            _SettingsInterface.modal.title = 'Remove User';
            _SettingsInterface.modal.text = 'Are you sure you want to remove this user?';
            _SettingsInterface.modal.onSubmit = () => this.removeInvite();
            _updateStore(_SettingsInterface);
            return;
        } else {
            _SettingsInterface.modal.ask = false;
        }

        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
        const response = await fetch.POSTJSON('SaveUser', { user: _user, authentication: userAuth });
        if (response.ok) {
            let res = await response.json();
            if (!res.authentication.success) {
                _SettingsInterface.data.authentication = res.authentication;
                _SettingsInterface.states.authenticate = true;
                _SettingsInterface.modal.name = 'RemoveInvite';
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
    };

    reset2FA = async (user?) => {
        const _SettingsInterface = get(SettingsInterface);
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
        let id = user ? user.id : '-1';

        if (user && user.id) {
            _SettingsInterface.data.userData = user;
        }

        const response = await fetch.POSTJSON('reset2fa', { userID: id, authentication: userAuth });
        if (response.ok) {
            let res = await response.json();

            if (!res.authentication.success) {
                _SettingsInterface.data.authentication = res.authentication;
                _SettingsInterface.states.authenticate = true;
                _SettingsInterface.modal.open = true;
                _SettingsInterface.modal.name = 'Reset2FA';
            } else {
                _SettingsInterface.data.authentication = undefined;
                _SettingsInterface.states.authenticate = false;
                _SettingsInterface.modal = clone(SettingsMethods.modal);
                // _SettingsInterface.states.saveSuccess = true;

                // INVALIDATE the login only if user is the current user. id = -1 means current user
                if (id === '-1') {
                    userLogoff(); // method from login services
                }
            }
            _updateStore(_SettingsInterface);
        }
    };

    changePassword = async (openModal = false) => {
        const _SettingsInterface = get(SettingsInterface);
        if (openModal) {
            _SettingsInterface.modal.name = 'PasswordChangeModal';
            _SettingsInterface.modal.title = 'Change Password';
            _SettingsInterface.modal.open = true;

            _updateStore(_SettingsInterface);
            return;
        }
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
        _SettingsInterface.data.passwordObj.authentication = userAuth;

        const response = await fetch.POSTJSON('changePassword', _SettingsInterface.data.passwordObj);
        if (response.ok) {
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
        } else {
            let res = await response.json();
            _SettingsInterface.modal.text = res.errors[0].Value;
            _SettingsInterface.modal.type = 'error';
            _SettingsInterface.modal.open = true;
            _SettingsInterface.modal.error = true;
        }

        _updateStore(_SettingsInterface);
    };

    changePin = async () => {
        const _SettingsInterface = get(SettingsInterface);
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};

        _SettingsInterface.data.pinObj.authentication = userAuth;
        // newPinObj.authentication = userAuth;

        const response = await fetch.POSTJSON('resetPin', _SettingsInterface.data.pinObj);
        if (response.ok) {
            let res = await response.json();

            if (!res.authentication.success) {
                _SettingsInterface.data.authentication = res.authentication;
                _SettingsInterface.states.authenticate = true;
                _SettingsInterface.modal.open = true;
            } else {
                _SettingsInterface.data.authentication = undefined;
                _SettingsInterface.states.authenticate = false;
                _SettingsInterface.states.saveSuccess = true;
                _SettingsInterface.modal = clone(SettingsMethods.modal);
            }
            _updateStore(_SettingsInterface);
            // return res;
        }
    };

    resetQuestions = async () => {
        const _SettingsInterface = get(SettingsInterface);
        let userAuth = _SettingsInterface.data.authentication ? _SettingsInterface.data.authentication : {};
        const response = await fetch.POSTJSON('resetQuestions', { userID: -1, authentication: userAuth });
        if (response.ok) {
            let res = await response.json();

            if (!res.authentication.success) {
                _SettingsInterface.data.authentication = res.authentication;
                _SettingsInterface.states.authenticate = true;
                _SettingsInterface.modal.open = true;
            } else {
                _SettingsInterface.data.authentication = undefined;
                _SettingsInterface.states.authenticate = false;
                _SettingsInterface.modal = clone(SettingsMethods.modal);
                // INVALIDATE login, so relogin will ask for Secret Questions again
            }
            _updateStore(_SettingsInterface);
        }
    };

    getUserProfiles = async (user) => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.data.userData = user;

        const response = await fetch.POSTJSON('getUserProfiles', user.id);
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.modal.open = true;
            _SettingsInterface.modal.name = 'RestrictPayeesModal';
            _SettingsInterface.modal.title = `Restrict Payees for ${user.username}`;
            _SettingsInterface.data.profiles = res;

            _updateStore(_SettingsInterface);
        }
    };

    saveUserProfiles = async (ids) => {
        const _SettingsInterface = get(SettingsInterface);
        let userID = _SettingsInterface.data.userData.id;

        const response = await fetch.POSTJSON('saveUserProfiles', { userID, ids });
        if (response.ok) {
            _SettingsInterface.states.payeesRestrict = true;
            _updateStore(_SettingsInterface);
        }
        console.log(ids);
    };
}

export class Approvals {
    getRulesData = async () => {
        const _SettingsInterface = get(SettingsInterface);

        // const response = await fetch.POSTJSON("usersTransactionApprovalRules", {})
        const response = await fetch.POST('getApprovalRules', {});
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.approvalRules = res;
            _updateStore(_SettingsInterface);
        }
    };

    editApproval = (approval = {}) => {
        const _SettingsInterface = get(SettingsInterface);
        if (Object.keys(approval).length !== 0) {
            _SettingsInterface.states.approvalEdit = true;
            _SettingsInterface.objects.approval = approval;
        } else {
            _SettingsInterface.objects.approval = {
                ToType: 0,
                DayInterval: 1,
                AmountFiat: 0,
            };
        }

        _SettingsInterface.states.approvalForm = true;

        _updateStore(_SettingsInterface);
    };

    resetUsers = () => {
        const _SettingsInterface = get(SettingsInterface);
        if (_SettingsInterface.objects.approval) {
            if (_SettingsInterface.objects.approval.ApproveBy1a == undefined || _SettingsInterface.objects.approval.ApproveBy1a == 0) {
                _SettingsInterface.objects.approval.ApproveBy2a = 0;
                _SettingsInterface.objects.approval.ApproveBy3 = 0;
                _SettingsInterface.objects.approval.ApproveBy4 = 0;
                _SettingsInterface.objects.approval.ApproveBy5 = 0;
            } else if (_SettingsInterface.objects.approval.ApproveBy2a == 0) {
                _SettingsInterface.objects.approval.ApproveBy3 = 0;
                _SettingsInterface.objects.approval.ApproveBy4 = 0;
                _SettingsInterface.objects.approval.ApproveBy5 = 0;
            } else if (_SettingsInterface.objects.approval.ApproveBy3 == 0) {
                _SettingsInterface.objects.approval.ApproveBy4 = 0;
                _SettingsInterface.objects.approval.ApproveBy5 = 0;
            } else if (_SettingsInterface.objects.approval.ApproveBy4 == 0) {
                _SettingsInterface.objects.approval.ApproveBy5 = 0;
            }
        }
        _updateStore(_SettingsInterface);
    };

    saveRulesData = async () => {
        const _SettingsInterface = get(SettingsInterface);
        if (_SettingsInterface.objects.approval.ID > 0) {
            _SettingsInterface.objects.approval.status = 3; // updated status
        } else {
            _SettingsInterface.objects.approval.ID = 0;
            _SettingsInterface.objects.approval.status = 2; // new added status
        }
        // required to parse due to text type
        if (typeof _SettingsInterface.objects.approval.AmountFiat == 'string') {
            _SettingsInterface.objects.approval.AmountFiat = parseFloat(_SettingsInterface.objects.approval.AmountFiat.replace('$', ''));
        }
        // _SettingsInterface.objects.approval.AmountFiat = parseFloat(_SettingsInterface.objects.approval.AmountFiat.replace('$', ''));

        const response = await fetch.POST('saveApprovalRules', _SettingsInterface.objects.approval);
        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.states.approvalSaved = true;
            //   _SettingsInterface.data.approvalRules = res;
            _updateStore(_SettingsInterface);
            this.getRulesData();
        }
    };
}

export class Billing {
    getTransactionFees = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('getTransactionFees');

        if (response.ok) {
            let res = await response.json();
            _SettingsInterface.data.transactionFees = res.terms;
            _SettingsInterface.data.transactions = res.transactions;
            _updateStore(_SettingsInterface);
        }
    };

    getTransactionFeeDetails = async (event) => {
        if (!event) return;
        const _SettingsInterface = get(SettingsInterface);

        const fullTR = event.fullTR;
        let transactionID = fullTR.querySelector('#transactionID').textContent;

        if (transactionID) {
            const response = await fetch.POSTJSON('getTransactionFeeDetails', transactionID);
            // let res = { "fromAmount": 7551.2000, "toAmount": 7772.3142, "fee": 0.4900, "withdrawLoss": -221.1142,
            // 	"fees": [
            // 		{
            // 			"Type": "Service Fee",
            // 			"Cost": 0.4900,
            // 			"From": null,
            // 			"To": null
            // 		},
            // 		{
            // 			"Type": "Network Transfer",
            // 			"Cost": 3.66,
            // 			"From": "1HGg...NH2U",
            // 			"To": "1DsD...ZHr4"
            // 		},
            // 		{
            // 			"Type": "Transaction Cost",
            // 			"Cost": 3.671,
            // 			"From": null,
            // 			"To": null
            // 		},
            // 		{
            // 			"Type": "Exchange",
            // 			"Cost": 5.8605,
            // 			"From": null,
            // 			"To": null
            // 		}
            // 	],
            // 	"transactions": null
            // };
            if (response.ok) {
                let res = await response.json();
                _SettingsInterface.data.transactionID = transactionID;
                _SettingsInterface.data.singleTransaction = res;
                _updateStore(_SettingsInterface);
            }
        }
    };

    clearTransactionID = () => {
        const _SettingsInterface = get(SettingsInterface);
        _SettingsInterface.data.transactionID = null;
        _SettingsInterface.data.singleTransaction = null;
        _updateStore(_SettingsInterface);
    };

    openModal = (modalName) => {
        const _SettingsInterface = get(SettingsInterface);
        if (modalName) {
            _SettingsInterface.modal.open = true;
            _SettingsInterface.modal.name = modalName;
            _updateStore(_SettingsInterface);
        }
    };
    saveReplenishAmount = async () => {
        const _SettingsInterface = get(SettingsInterface);
        let replenishAmount = _SettingsInterface.data.customer.feeReplenishAmount;
        const response = await fetch.POSTJSON('saveReplenishAmount', replenishAmount);

        if (response.ok) {
            let res = await response;
            _SettingsInterface.states.saveReplenish = true;
            _updateStore(_SettingsInterface);
        }
    };

    saveReplenishFeeAmount = async (amount) => {
        const _SettingsInterface = get(SettingsInterface);

        const response = await fetch.POSTJSON('replenishFeeAccount', amount);

        if (response.ok) {
            //   let res = await response.json();
            _SettingsInterface.states.saveReplenish = true;
            _updateStore(_SettingsInterface);
        }
    };

    getMerchantSettings = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POST('getMerchantSettings');

        if (response.ok) {
            let res = await response.json();
            console.log(res);
            _SettingsInterface.data.gateway = res.Settings;
            _updateStore(_SettingsInterface);
        }
    };

    saveMerchantSettings = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON('saveMerchantSettings', _SettingsInterface.data.gateway);

        if (response.ok) {
            _SettingsInterface.states.saveMerchantSettings = true;
            _updateStore(_SettingsInterface);
        }
    };

    generateMerchantAPI = async () => {
        const _SettingsInterface = get(SettingsInterface);
        const response = await fetch.POSTJSON('generateMerchantAPI', { Authentication: {} });

        if (response.ok) {
            let res = await response.json();

            //   _updateStore(_SettingsInterface);
        }
    };
}
