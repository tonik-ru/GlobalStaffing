import { writable, get } from 'svelte/store';
import fetch from '../../services/utilities/fetch';
import Storage from '../../services/utilities/storage';
import { collectFingerprint } from './../../services/utilities/fingerprint';
import fullPageLoader from '../../components/loaders/FullpageLoader';
import { sessionSettings } from '../../services/utilities/stores'

export const storage = new Storage();

const LoginMethods = {
    screens: {
        login: false,
        register: false,
        kyc : false
    },
    states: {
        login: false,
        reset: false,
        recover: false,
        enter2fa: false,
        create2fa: false,
        customers: false,
        questions: false,
        kyc_complete : false
    },
    objects: {
        loginObj: undefined,
        companyList: undefined,
    }
}

const LoginMethodsReset = {
    screens: {
        login: false,
        register: false,
        kyc : false
    },
    states: {
        login: false,
        reset: false,
        recover: false,
        enter2fa: false,
        create2fa: false,
        customers: false,
        questions: false,
        kyc_complete : false
    },
    objects: {
        loginObj: undefined,
        companyList: undefined,
    }
}

export const LoginInterface = writable(LoginMethods);

export const screenLoad = (screen) => {
    LoginInterface.update(value => {
        value.screens = {...LoginMethodsReset.screens}
        value.screens[screen] = true;
        return value;
    });
}
export const stateLoad = (state) => {
    LoginInterface.update(value => {
        value.states = {...LoginMethodsReset.states}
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
		
		const res = await fetch.POSTJSON("usersLogin", this.passObj);
		
		if (res.ok) {
			_LoginInterface.objects.loginObj = await res.json();
			if (_LoginInterface.objects.loginObj["captcha"] == true) {
				fullPageLoader()
				import('recaptcha-v3')
				.then(module => {
					module.load("6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr").then((recaptcha) => {
						recaptcha.execute('submit').then((token) => {
							_LoginInterface.objects.loginObj["captcha"] = token;
							fullPageLoader(false)
							console.log("captcha token" + token)
						});
					});
				});
			}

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
                stateLoad("customers");
				//resetView();
				//companyList = _LoginInterface.objects.loginObj.data;
                _LoginInterface.objects.companyList = _LoginInterface.objects.loginObj.data;
			}

			// 2FA
			if (_LoginInterface.objects.loginObj.status == 20) {
				//resetView();
                if (_LoginInterface.objects.loginObj.data && _LoginInterface.objects.loginObj.data.entryKey) { // add this when done testin:  && !loginObj.data.exists
                    stateLoad("create2fa")
					//create2FA = true;
				} else {
                    stateLoad("enter2fa")
					//enter2FA = true;
				}
			}

			// SECURITY QUESTIONS
			if (_LoginInterface.objects.loginObj.status == 35) {
				//resetView();
				//askQuestions = true;
                stateLoad("questions")
			}

			// RESET PASSWORD
			if (_LoginInterface.objects.loginObj.status == 30) {
				//switchMode("recover")
                stateLoad("reset")
			}

			// KYC NEEDED
			if (_LoginInterface.objects.loginObj.status == 42) {
				//resetView();
				//switchMode("kyc");
                screenLoad("kyc")
				return;
			}

			// LOGIN SUCCESSFUL
			if (_LoginInterface.objects.loginObj.status == 200) {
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
					fullPageLoader();
					setTimeout(() => {
						window.location.href = _LoginInterface.objects.loginObj.waitingURL;
					}, 200);
				}
            }
            
            LoginInterface.update(value => value = _LoginInterface);

		} else {
			//modalData = await res.json();

			// // handle password reset code sent to user // else show error normally
			// if (modalData && modalData["errors"] && modalData["errors"][0] && modalData["errors"][0].ID == "info" &&  modalData["errors"][0].Value == 'Password Required') {
			// 	import('../modals/Success.svelte').then(res => {
			// 		modalComponent = res.default;
			// 		modalProps["title"] = "Password Reset Code Sent";
			// 		modalProps["text"] = "We have sent you a reset password code into your inbox. Use it to set a new password.";
			// 		modalOpen = true;
			// 	});
			// } else {
			// 	import('../modals/Error.svelte').then(res => {
			// 		modalComponent = res.default;
			// 		modalOpen = true;
			// 	});
			// }
		}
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
		fullPageLoader();
		import('recaptcha-v3')
		.then(module => {
			module.load("6LcQeAgdAAAAALHRCmR1becUnCYrF33vBtysrnNr").then((recaptcha) => {
				recaptcha.execute('submit').then((token) => {
					fullPageLoader(false);
					this.passObj["captcha"] = token;
					this.userLogin(this.passObj);
				});
			});
		});
	}
	
    submitNewPassword = () => {
		this.passObj["passr"] = this.passResetCode;
		this.passObj["passn"] = this.pass;
		this.userLogin(this.passObj);
	}
}

export const userLogoff = async () => {
    let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = false;
    const response = await fetch.POSTJSON("usersLogoff", passObj);
    storage.deleteCookie("lauc");
    storage.remove("bbMenus");
    //loginObj = undefined;
    location.reload();
}

export const switchUser = async () => {
    let passObj = {};
    passObj["lauc"] = storage.getCookie("lauc");
    passObj["lld"] = storage.getCookie("lld");
    passObj["switch"] = true
    const response = await fetch.POSTJSON("usersLogoff", passObj);
    storage.remove("bbMenus");
    location.reload();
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