import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import Storage from '../../services/utilities/storage';
import {UpdateStore} from '../../services/utilities/stores';
import { collectFingerprint } from './../../services/utilities/fingerprint';
import fullPageLoader from '../../components/loaders/FullpageLoader';
import clone from 'just-clone';
import { LOCATION_ORIGIN } from '../../services/utilities/urls'
import { getSessionSettings } from '../../main-shared'
import { load } from 'recaptcha-v3'
import { ModalCreate } from '../modals/modalHandler'
import { accountInformation } from '../../services/utilities/stores'

let invitationKey = "";

export const storage = new Storage();
const modal = new ModalCreate();
const updateStore = new UpdateStore;

/* /////// GENERAL SESSION/USER SERVICES /////// */

export const clearSession = (auto = false) => {
	if (auto == false) {
		storage.deleteCookie("lauc");
	}
    storage.remove("bbMenus");
    storage.remove("bbHdr");
    storage.remove("sessionSettings");
    storage.remove("getAccounts");
}

export const forceuserLogoff = async () => {
	userLogoff(false,true,true);
}

export const userLogoff = async (auto = false, refresh = true, force = false) => {
	let account = get(accountInformation);
	if (account && account.loginStatus != 200 && !force) return;

	fullPageLoader();
	let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = false;
    const response = await fetch.POSTJSON("usersLogoff", passObj);
	clearSession(auto);
    
	fullPageLoader(false);
	
	if (refresh) {
		if (auto) {
			location.replace("/login?sessionexpired=1");
		} else {
			location.replace("/login");
		}
	} else {
		await getSessionSettings();
	}
    // if (!location.pathname.toLowerCase().startsWith("/login")) {
    //     location.replace("/login");
    // }
}

export const switchUser = async () => {
	fullPageLoader();
	let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = true
    const response = await fetch.POSTJSON("usersLogoff", passObj);
	clearSession();
	fullPageLoader(false);
    if (!location.pathname.toLowerCase().startsWith("/login")) {
        location.replace("/login");
    }
}


export const handleInvite = async (type) => {
	if (type == "login") {
		loginScreen("login");
		loginState("login");
	} else {
		loginScreen("register");
	}

	// if (invitationKey) {
	// 	let updateObj = new updateStore;
	// 	updateObj.store = LoginInterface;
	// 	updateObj.object = "states";
	// 	updateObj.key = "inviteKey";
	// 	updateObj.value = invitationKey;
	// 	updateObj.update();
	// }
}

export const runCaptcha = async () => {
	fullPageLoader()
	const recaptcha = await load('6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr');
	const token = await recaptcha.execute('login');
	fullPageLoader(false)
	return token;
}

export const loadState = async (query) => {
	if (query.indexOf("invite=") > -1) {
		invitationKey = query.split("invite=")[1];
		await userLogoff(false, false);
		loginScreen("invite");
	} else if (query.indexOf("register=") > -1) {
		await userLogoff(false, false);
		loginScreen("register");
	} else if (query.indexOf("reset=") > -1) {
		loginScreen("login");
		let resetCode = query.split("reset=")[1];
		//updateLogin.states("passResetCode", resetCode);
		loginState("recover");
		const _LoginInterface = get(LoginInterface);
		_LoginInterface.states.passResetCode = resetCode;
		updateStore.store = LoginInterface;
		updateStore.value = _LoginInterface;
		updateStore.update();
	} else if (query.indexOf("getKYC") > -1) {
		let account = get(accountInformation);
		if (account.isLoggedIn) {
			let kyc = new KYC;
			let get = await kyc.getKYC();
			if (get) {
				loginScreen("kyc"); // load KYC page (user forced kyc not a part of login)
			} else {
				loginScreen("login");
				loginState("login");
			}
		} else {
			loginScreen("login");
			loginState("login");
		}
	} else {
		loginScreen("login");
		loginState("login");
	}
}

/* /////// REGISTRATION SERVICES /////// */

const RegisterMethods = {
    states: {
        terms: false,
        //register: false,
        registerForm: false,
        activeStep : "",
        regCompleted: false
    },
    objects: {
        registerObj: undefined,
        error: undefined,
        modal: undefined,
    }
}
export const RegisterInterface = writable(clone(RegisterMethods));
export const registerState = (state) => {
    RegisterInterface.update(value => {
        value.states = {...RegisterMethods.states}
        value.states[state] = true;
        return value;
    });
}

export class Register {

    inviteKey: string;
    registerKey: string;
    passObj: object = {};
	tempID: string;
	email: string;
	fName: string;
	lName: string;
	phoneN: string;
	phoneC: string;
	phoneDetails :any;
	countryCode: string;
	userName: string;
	pass: string;
	passConfirm: string;
	q1: string;q2: string;q3: string;a1: string;a2: string;a3: string;
	emailCode: string;
	smsCode: string;

    userRegister = async (object?) => {

        const _RegisterInterface = get(RegisterInterface);

		if (object) {
			this.passObj = object;
		}
		if (this.inviteKey) {
			this.passObj["inviteData"] = this.inviteKey;
		} else if (this.registerKey) {
			this.passObj["registerKey"] = this.registerKey;
		}
		if(this.tempID) {
			this.passObj["tempID"] = this.tempID;
		}
		if(this.phoneDetails) {
			this.passObj["phoneDetails"] = this.phoneDetails;
		}

		if (invitationKey) {
			this.passObj["inviteData"] = invitationKey;
			this.passObj["registerKey"] = "EtkjEzD3nTOL8q";
		}

		const response = await fetch.POSTJSON("usersRegister", this.passObj);
		if (response.ok) {
			_RegisterInterface.objects.registerObj = await response.json();
            RegisterInterface.update(value => value = _RegisterInterface);

			if (_RegisterInterface.objects.registerObj.tempID) {
				this.tempID = _RegisterInterface.objects.registerObj.tempID;
			}

			if (_RegisterInterface.objects.registerObj.phoneDetails) {
				this.phoneDetails = _RegisterInterface.objects.registerObj.phoneDetails;
			}

			// REGISTER STEP 1 - TERMS
			if (this.passObj["wizardStep"] == 1) {
                registerState("terms")
			}

			// REGISTER STEP 2 - REGISTER FORM
            if (this.passObj["wizardStep"] == 2) {
				// resetView();
				// regCompleted = false;
				// registerForm = true;
                // register = true;
                registerState("registerForm")
                _RegisterInterface.states.activeStep = "user";

				/* prefill fields if available (invite) */
				if (_RegisterInterface.objects.registerObj["emailAddress"]) this.email = _RegisterInterface.objects.registerObj["emailAddress"];
				if (_RegisterInterface.objects.registerObj["firstName"]) this.fName = _RegisterInterface.objects.registerObj["firstName"];
				if (_RegisterInterface.objects.registerObj["lastName"]) this.lName = _RegisterInterface.objects.registerObj["lastName"];
				
			}

            
			// VERIFIED REGISTER FORM
            if (this.passObj["wizardStep"] == 3) {
                //_RegisterInterface.states.registerForm = false;
                _RegisterInterface.states.activeStep = "verification";
				// registerForm = false;
				// activeStep = "verification";
			}

			// REGISTRATION COMPLETED // SUCCESS
            if (this.passObj["wizardStep"] == 4) {
                _RegisterInterface.states.registerForm = false;
                _RegisterInterface.states.regCompleted = true;
				// registerForm = false;
				// regCompleted = true;
				
            }
            
            RegisterInterface.update(value => value = _RegisterInterface);
			console.log(_RegisterInterface.objects.registerObj);
		} else {
			_RegisterInterface.objects.error = await response.json();
			// modal.modalType = "Error";
			// modal.modalOpen = true;
			// modal.modalData = _RegisterInterface.objects.error;
			// modal.create();

			_RegisterInterface.objects.modal = {
				modalType: "Error",
				modalData : _RegisterInterface.objects.error,
				modalOpen : true
			}

			// decide either to take them back to reg step 1 (user info) or step 2 (security questions)
			if (_RegisterInterface.objects.error && _RegisterInterface.objects.error["errors"] && this.passObj["wizardStep"] == 3) {
				let eFirstStep;
				let eSecondStep;
				for (let er of _RegisterInterface.objects.error["errors"]) {
					if (er.Value2 == "q") {
						eSecondStep = true;
					} else {
						eFirstStep = true;
					}
				}
				if (eFirstStep && !eSecondStep) {
					_RegisterInterface.states.activeStep = "user";
				} else if (!eFirstStep && eSecondStep) {
					_RegisterInterface.states.activeStep = "security";
				} else {
					_RegisterInterface.states.activeStep = "user";
				}
			}

			// if error is on first step (terms) // usually invalid invitation key or no register key
			if (this.passObj["wizardStep"] == 1) {
				_RegisterInterface.objects.modal = {..._RegisterInterface.objects.modal,
                    dispatch: "reject"
                }
			}
			
			if (!this.inviteKey && !this.registerKey) {
                _RegisterInterface.objects.modal = {..._RegisterInterface.objects.modal,
                    dispatch: "reject"
                }
                setTimeout(() => {
                    _RegisterInterface.objects.modal = {..._RegisterInterface.objects.modal,
                        modalOpen : false,
                        modalComponent: undefined,
                    }
                    RegisterInterface.update(value => value = _RegisterInterface);
				}, 5000);
            }
            
            RegisterInterface.update(value => value = _RegisterInterface);
		}
    }
    

    registerWizardStep = async (step) => {
		let regParent = document.getElementById("registerFields");
		if (regParent) regParent.scrollIntoView({behavior: 'smooth'});
        const _RegisterInterface = get(RegisterInterface);

		if (step == 1) {
			this.passObj["wizardStep"] = 1;
			this.userRegister();
		}
		if (step == 2) {

			const captcha = await runCaptcha();
			this.passObj["captcha"] = captcha;
			_RegisterInterface.states.activeStep = "user";
			this.passObj["wizardStep"] = 2;
			this.userRegister(this.passObj);

		}
		if (step == 3) {
			// SECURITY QUESTIONS
            registerState("registerForm");
            _RegisterInterface.states.activeStep = "security";
		}
		if (step == 4) {
			// REGISTER SEND
			this.passObj["wizardStep"] = 3;
			this.passObj["emailAddress"] = this.email;
			this.passObj["firstName"] = this.fName;
			this.passObj["lastName"] = this.lName;
			this.passObj["phoneCountry"] = this.countryCode;
			this.passObj["phone"] = this.phoneN;
			this.passObj["username"] = this.userName;
			this.passObj["password"] = this.pass;
			this.passObj["q1"] = this.q1;
			this.passObj["q2"] = this.q2;
			this.passObj["q3"] = this.q3;
			this.passObj["a1"] = this.a1;
			this.passObj["a2"] = this.a2;
			this.passObj["a3"] = this.a3;
			this.userRegister(this.passObj);
		}
		if (step == 5) {
			// ENTER SMS CODE
			this.passObj["wizardStep"] = 4;
			this.passObj["emailCode"] = this.emailCode;
			this.passObj["smsCode"] = this.smsCode;
			this.userRegister(this.passObj);
        }
        
        RegisterInterface.update(value => value = _RegisterInterface);
    }


    stepBack = (step) => {
        let regParent = document.getElementById("registerFields");
		if (regParent) regParent.scrollIntoView({behavior: 'smooth'});
        
		if (step == 1) {
            const _RegisterInterface = get(RegisterInterface);
            registerState("registerForm")
			_RegisterInterface.states.activeStep = "user";
			this.passObj["wizardStep"] = 2;
            RegisterInterface.update(value => value = _RegisterInterface);
        }
	}



}

/* /////// LOGIN SERVICES /////// */

const LoginMethods = {
    screens: {
        login: false,
        register: false,
		kyc: false,
		invite: false
    },
	states: {
		waiting: false,
        login: false,
        reset: false,
        recover: false,
        enter2fa: false,
        create2fa: false,
        customers: false,
        questions: false,
		kyc_complete: false,
		passResetCode : "",
		inviteKey : ""
    },
    objects: {
        loginObj: undefined,
        companyList: undefined,
        error: undefined,
        modal: undefined,
    }
}
export const LoginInterface = writable(clone(LoginMethods));
export const loginScreen = (screen) => {
    LoginInterface.update(value => {
        value.screens = {...LoginMethods.screens}
		value.screens[screen] = true;
        return value;
    });
}
export const loginState = (state) => {
    LoginInterface.update(value => {
        value.states = {...LoginMethods.states}
		value.states[state] = true;
        return value;
    });
}

export class Login {

    user: string;
    pass: string;
    fp: string;
    lad: string;
	lld: string;
	lauc: string;
    passObj: object = {};
    q1: string; q2: string; q3: string; a1: string; a2: string; a3: string;
    rememberDevice : boolean;
    resetPassEmail: string;
    passResetCode: string;
	user2FACode: string;

    userLogin = async (object?) => {

        const _LoginInterface = get(LoginInterface);
        const _account = get(accountInformation);

		if (object) {
			this.passObj = object;
		}
		if (this.user && this.pass) {
			this.passObj["userid"] = this.user;
			this.passObj["pass"] = this.pass;
		}
		if (!this.passObj["fingerprint"] && collectFingerprint()) {
			this.fp = collectFingerprint();
			this.passObj["fingerprint"] = this.fp;
		}

		if (invitationKey) {
			this.passObj["inviteData"] = invitationKey;
		}

		// pass lad if exists in storage and is login process
		if ( _LoginInterface.screens.login  && (storage.getCookie("lad") || this.lad)) {
			this.passObj["lad"] = this.lad ? this.lad : storage.getCookie("lad");
		}
		if (_LoginInterface.screens.login && (storage.getCookie("lld") || this.lld)) {
			this.passObj["lld"] = this.lld ? this.lld : storage.getCookie("lld");
		}
		if (_LoginInterface.screens.login && (storage.getCookie("lauc") || this.lauc)) {
			this.passObj["lauc"] = this.lauc ? this.lauc : storage.getCookie("lauc");
		}
		
		if ((_LoginInterface.objects.error && _LoginInterface.objects.error.captcha) || _account.captchaNeeded) {
			const captcha = await runCaptcha();
			this.passObj["captcha"] = captcha;
		}

		const res = await fetch.POSTJSON("usersLogin", this.passObj);
		if (res.ok) {
			_LoginInterface.objects.loginObj = await res.json();
			LoginInterface.update(value => value = _LoginInterface);


			// pass lad if received from server response, if no lad, remove it from cookies
			if (_LoginInterface.objects.loginObj["lad"]) {
				this.lad = _LoginInterface.objects.loginObj["lad"]
			} else {
				storage.deleteCookie("lad");
			}
			if (!this.passObj["lauc"] && _LoginInterface.objects.loginObj["lauc"]) {
				this.lauc = _LoginInterface.objects.loginObj["lauc"]
			}
			if (!this.passObj["lld"] && _LoginInterface.objects.loginObj["lld"]) {
				this.lld = _LoginInterface.objects.loginObj["lld"]
			}

			// COMPANY LIST
			if (_LoginInterface.objects.loginObj.status == 38) {
					loginState("customers");
				//resetView();
				//companyList = _LoginInterface.objects.loginObj.data;
				_LoginInterface.objects.companyList = _LoginInterface.objects.loginObj.data;
			}

			// 2FA
			if (_LoginInterface.objects.loginObj.status == 20) {
				//resetView();
				if (_LoginInterface.objects.loginObj.data && _LoginInterface.objects.loginObj.data.entryKey) { // add this when done testin:  && !loginObj.data.exists
					loginState("create2fa")
					//create2FA = true;
				} else {
					loginState("enter2fa")
					//enter2FA = true;
				}
			}

			// SECURITY QUESTIONS
			if (_LoginInterface.objects.loginObj.status == 35) {
				//resetView();
				//askQuestions = true;
				loginState("questions")
			}

			// RESET PASSWORD
			if (_LoginInterface.objects.loginObj.status == 30) {
				//switchMode("recover")
				loginState("reset")
			}

			// KYC NEEDED
			if (_LoginInterface.objects.loginObj.status == 42) {
				//resetView();
				//switchMode("kyc");
				loginScreen("kyc")
				return;
			}

			// LOGIN SUCCESSFUL
			if (_LoginInterface.objects.loginObj.status == 200) {

				if (window.location.search.indexOf("getKYC") > -1) {
					LoginInterface.update(value => value = _LoginInterface);
					await getSessionSettings(); // loadState will check for user logged in so session needs to be checked before
					loadState(window.location.search);
					return;
				}

				if (_LoginInterface.objects.loginObj["lauc"]) {
					storage.setCookie("lauc", _LoginInterface.objects.loginObj["lauc"], 1);
				}
				if (_LoginInterface.objects.loginObj["lld"]) {
					storage.setCookie("lld", _LoginInterface.objects.loginObj["lld"], 180);
				}
				if (this.rememberDevice && _LoginInterface.objects.loginObj["lad"]) {
					storage.setCookie("lad", _LoginInterface.objects.loginObj["lad"], 30);
				}
                if (window.location.pathname.toLowerCase().startsWith("/login")) {
                    LoginInterface.update(value => value = _LoginInterface);
					fullPageLoader();
					setTimeout(() => {
						window.location.href = _LoginInterface.objects.loginObj.waitingURL;
					}, 200);
				}
            }
            
            LoginInterface.update(value => value = _LoginInterface);

        } else {
            _LoginInterface.objects.error = await res.json();
			//modalData = await res.json();

			// handle password reset code sent to user // else show error normally
			if (_LoginInterface.states.reset) {
				modal.modalType = "Success";
				modal.modalOpen = true;
				modal.modalTitle = "Password Reset Code Sent";
				modal.modalText = "If you have entered a valid email address, check your inbox for a reset code link.";
				modal.create();
				// _LoginInterface.objects.modal = {
				// 	// modalComponent: res.default,
				// 	modalProps: {
				// 		title : "Password Reset Code Sent",
				// 		text : "We have sent you a reset password code into your inbox. Use it to set a new password.",
				// 	},
				// 	modalOpen : true
				// }
                // await import('../modals/Success.svelte').then(res => {
				// });
			} else {
				modal.modalType = "Error";
				modal.modalOpen = true;
				modal.modalData = _LoginInterface.objects.error;
				modal.create();
				// _LoginInterface.objects.modal = {
				// 	// modalComponent : res.default,
				// 	modalOpen : true
				// }
				// await import('../modals/Error.svelte').then(res => {
				// });
			}

            LoginInterface.update(value => value = _LoginInterface);
		}
	}
	
	waitingUI = () => {
		const _LoginInterface = get(LoginInterface);
		loginState("waiting");
	}

	submit2FA = async () => {
		this.passObj["twoFA"] = this.user2FACode;
		await this.userLogin(this.passObj);
		delete this.passObj["twoFA"];
	}

	selectCustomer = async (id) => {
		this.passObj["customerID"] = id;
		this.userLogin(this.passObj);
	}

	companyPin = async (pin,item,id) => {
		event.preventDefault();
        event.stopPropagation();
        const _LoginInterface = get(LoginInterface);
        let cList = _LoginInterface.objects.companyList;
		if (pin) {
			cList["pinned"].push(cList["notpinned"][item]);
			cList["notpinned"].splice(item, 1);
			cList["pinned"].sort(function(a, b){
				if(a.name < b.name) { return -1; }
				if(a.name > b.name) { return 1; }
				return 0;
			});
		} else {
			cList["notpinned"].push(cList["pinned"][item]);
			cList["pinned"].splice(item, 1);
			cList["notpinned"].sort(function(a, b){
				if(a.name < b.name) { return -1; }
				if(a.name > b.name) { return 1; }
				return 0;
			});
		}
		await fetch.POSTJSON("saveCustomerPin", {id:id, pinned:pin}); 
        _LoginInterface.objects.companyList = cList;
        LoginInterface.update(value => value = _LoginInterface);
	}

	submitSecQ = async () => {
		this.passObj["q1"] = this.q1;
		this.passObj["q2"] = this.q2;
		this.passObj["q3"] = this.q3;
		this.passObj["a1"] = this.a1;
		this.passObj["a2"] = this.a2;
		this.passObj["a3"] = this.a3;
		await this.userLogin(this.passObj);
		delete this.passObj["q1"], this.passObj["q2"], this.passObj["q3"], this.passObj["a1"], this.passObj["a2"], this.passObj["a3"];
	}

	requestPassResetCode = async () => {
		this.passObj["emailAddress"] = this.resetPassEmail;
		const captcha = await runCaptcha();
		this.passObj["captcha"] = captcha;
		this.userLogin(this.passObj);
	}
	
	submitNewPassword = () => {
		const _LoginInterface = get(LoginInterface);
		this.passObj["passr"] = _LoginInterface.states.passResetCode;
		this.passObj["passn"] = this.pass;

		this.userLogin(this.passObj);
	}
}

/* /////// KYC SERVICES /////// */

export const KYCMethods = {
    states: {
        information: false,
        identity: false,
        kycComplete : false,
		activeStep: "",
    },
    objects: {
        kycData: undefined,
        kycDataNew: undefined,
		kycLookup: undefined,
        error: undefined,
		modal: undefined,
		businessDocuments: undefined,
		EINDocument: undefined,
        files: undefined,
        sumsubLoaded : false
    }
}
export const KYCInterface = writable(clone(KYCMethods));

export class KYC {

	passObj: object = {};
	kycObj: object = {};
	
	getKYC = async () => { 
		const res = await fetch.POSTJSON("usersGetKYC", {});
		if (res.ok) {
			const _LoginInterface = get(LoginInterface);
			_LoginInterface.objects.loginObj = await res.json();
			LoginInterface.update(value => value = _LoginInterface);
			return true;
		} else {
			console.log(await res.json())
			
			return false;
		}
		
	}

	saveKYC = async (object?) => {
		const _KYCInterface = get(KYCInterface);
		
		if (_KYCInterface.objects.kycDataNew) {
			this.passObj = _KYCInterface.objects.kycDataNew;
		}
		
		// upload business documents before submitting kyc form if business kyc
		if (_KYCInterface.objects.businessDocuments || _KYCInterface.objects.EINDocument) {
			
			if (_KYCInterface.objects.businessDocuments && _KYCInterface.objects.businessDocuments.accepted &&  _KYCInterface.objects.businessDocuments.accepted.FILES) {
				for (let i = 0; i < _KYCInterface.objects.businessDocuments.accepted.FILES.event.target.files.length; i++) {
					let data = await new FormData();
					data.append('file', _KYCInterface.objects.businessDocuments.accepted.FILES.event.target.files[i]);
					data.append('type', "5");
					const upload = await fetch.POSTFILE("SaveKYCdoc",data);
				}
			}

			if (_KYCInterface.objects.EINDocument && _KYCInterface.objects.EINDocument.accepted && _KYCInterface.objects.EINDocument.accepted.FILES) {
				for (let i = 0; i < _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files.length; i++) {
					let data = await new FormData();
					data.append('file', _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files[i]);
					data.append('type', "4");
					const upload = await fetch.POSTFILE("SaveKYCdoc",data);

				}
			}
		}

		const response = await fetch.POSTJSON("saveKYC", this.passObj);
		if (response.ok) {
			this.kycObj = await response.json();
			_KYCInterface.objects.kycDataNew = this.kycObj;
            //KYCInterface.update(value => value = _KYCInterface);

			if (this.kycObj["data"]) {
				_KYCInterface.objects.kycDataNew = this.kycObj["data"];
			}

			console.log(this.kycObj);

			if (_KYCInterface.objects.kycData && _KYCInterface.objects.kycData.sumSubToken && _KYCInterface.objects.kycData.kycMode == "user") {
				this.wizardStep(2);
			}
			
			// if Business - skip sumsub (for now) and show thank you
			if (_KYCInterface.objects.kycData && _KYCInterface.objects.kycData.kycMode != "user") {
				_KYCInterface.states.kycComplete = true;
			}

			KYCInterface.update(value => value = _KYCInterface);

		} else {
			_KYCInterface.objects.modal.modalData = await response.json();
			
			modal.modalType = "Error";
			modal.modalOpen = true;
			modal.modalData = _KYCInterface.objects.modal.modalData;
			modal.create();

			// await import('../modals/Error.svelte').then(res => {
			// 	_KYCInterface.objects.modal.modalComponent = res.default;
			// 	_KYCInterface.objects.modal.modalOpen = true;
			// });
		}
	}

	wizardStep = async (step) => {
		const _KYCInterface = get(KYCInterface);
		if (step == 1) {
			_KYCInterface.states.activeStep = "information";
			await this.checkDocuments(_KYCInterface);

		} else if (step == 2) {
			_KYCInterface.states.activeStep = "identity";
			setTimeout(()=> {
				this.launchWebSdk(_KYCInterface.objects.kycData.sumSubFlow);
			},200)
		}
	}

	checkDocuments = async (data) => {
		let kycData = data.objects.kycData;
		if (kycData && kycData.documents) {

			let businessDocs = [];
			let einDocs = [];
			for ( let doc of kycData.documents) {
				if (doc.Value == "5") {
					businessDocs.push(doc);
				} else if (doc.Value == "4") {
					einDocs.push(doc);
				}
			}

			if (businessDocs.length > 0) {
				data.objects.businessDocuments = {accepted: businessDocs}
			}
			if (einDocs.length > 0) {
				data.objects.EINDocument = {accepted: einDocs}
			}
			console.log(businessDocs)
			console.log(einDocs)

			KYCInterface.update(value => value = data);

		}
	}

	launchWebSdk = (name) => {
		const _KYCInterface = get(KYCInterface);

							// _KYCInterface.states.kycComplete = true;
							// KYCInterface.update(value => value = _KYCInterface);
							// return
		
		let accessToken = _KYCInterface.objects.kycData.sumSubToken;
		if (accessToken != "" && accessToken != "ERROR") {
			// let applicantEmail = "";
			// let applicantPhone = "";

			let snsWebSdkInstance = window["snsWebSdk"].Builder(_KYCInterface.objects.kycData.sumSubURL, name)
				.withAccessToken(accessToken, () => {
					// EXPIRATION HANDLER
					/* generate a new token and launch WebSDK again */
				})
				.withConf({
					lang: "en",
					uiConf: {
						customCss: LOCATION_ORIGIN + "/Content/sumsub.css"
                    },
					onMessage: (type, payload) => {
						console.log('WebSDK onMessage', type, payload)
						
                        if (type == "idCheck.onReady") {
                            let panel = document.querySelector("#sumSubPanel");
                            if (panel) panel.classList.remove("loadingBlock");
                        }
                        if (type == "idCheck.onInitialized") {
                            _KYCInterface.objects.sumsubLoaded = true;
                            KYCInterface.update(value => value = _KYCInterface);
                            let panel = document.querySelector("#sumSubPanel");
                            if (panel) panel.classList.add("initialized");
                           //this.handleIframeScroll();
                        }
						////if (typeof type != "undefined" && type.toString() == "idCheck.onResize") {
						////    let iframe = document.querySelector('#sum' + name + " iframe");
						////    let el_section = iframe.contentWindow.querySelector("section.content");
						////    console.log(el_section)
						////}
						let status = "";
						if (typeof type != "undefined" && type == "idCheck.applicantStatus") {
                            status = payload.reviewStatus;
						}
                        
						if (status == "pending") {
							/* show thank you */
							_KYCInterface.states.kycComplete = true;
							KYCInterface.update(value => value = _KYCInterface);
						}
					},
					onError: (error) => {
						console.log('WebSDK onError', error)
					},
                })
                .withOptions({ addViewportTag: false, adaptIframeHeight: true})
                .build()
            snsWebSdkInstance.launch('#sumSubPanel');   
            
		}
	}


	handleFilesSelect = async (event, type) => {
		const _KYCInterface = get(KYCInterface);
		let ev = event.detail;
		const { acceptedFiles, fileRejections } = event.detail;
		
		let files = {
			accepted: undefined,
			rejected: undefined
		}
	
		if (type == 5 &&  _KYCInterface.objects.businessDocuments &&  _KYCInterface.objects.businessDocuments.accepted) {
			files.accepted = _KYCInterface.objects.businessDocuments.accepted
		} else if (type == 4 &&  _KYCInterface.objects.EINDocument &&  _KYCInterface.objects.EINDocument.accepted) {
			files.accepted = _KYCInterface.objects.EINDocument.accepted
		}

		if (files && files.accepted) {
			files.accepted = [...files.accepted, ...acceptedFiles];
		} else {
			files.accepted = [...acceptedFiles];
		}
		if (files.accepted) {
			let f;
			if (ev.event.target.nodeName != "INPUT") {
				f = ev.event.target.querySelector("INPUT").files;
			} else {
				f = ev.event.target.files;
			}
			files.accepted.FILES = event.detail; // WILL ONLY UPLOAD IF "FILES" OBJECT IS ADDED
		}

		if (files && files.rejected) {
			files.rejected = [...files.rejected, ...fileRejections];
		} else { 
			files.rejected = [...fileRejections];
		}
		//uploadFiles(acceptedFiles)

		//const upload = await fetch.POSTFILE("SaveKYCdoc",data);
		//console.log(upload);
		
		if (type == 5) {
			_KYCInterface.objects.businessDocuments = files;
		} else {
			_KYCInterface.objects.EINDocument = files;
		}

		console.log(_KYCInterface);
		KYCInterface.update(value => value = _KYCInterface);
		
	}

	handleRemoveFile = (e, index, type) => {
		const _KYCInterface = get(KYCInterface);
		let files = type == 5 ? _KYCInterface.objects.businessDocuments : _KYCInterface.objects.EINDocument

		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];

		if (type == 5) {
			_KYCInterface.objects.businessDocuments = files;
		} else {
			_KYCInterface.objects.EINDocument = files;
		}

		KYCInterface.update(value => value = _KYCInterface);
	}

}





	/*
	Public Enum eLoginStatus As Integer
		None = 0
		Success = 200
		needLAD = 1
		need2fa = 20
		passReset = 30
		missingQuestions = 35
		chooseCustomer = 38
		needKYC = 42
	End Enum
	*/
	//there is /usersLogin and /usersLogoff
	
	/*
	
	Public Class LoginInput
		Public Property userid As String
		Public Property pass As String
		Public Property captcha As String
		Public Property inviteData As String
		Public Property fingerprint As String
		Public Property lad As String
		Public Property lauc As String
		Public Property lld As String
	End Class

	*/