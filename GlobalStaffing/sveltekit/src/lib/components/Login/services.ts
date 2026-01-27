import { writable, get } from 'svelte/store';
import fetch, { fetchCache, lastActivityTimestamp, userInactivePromptStore } from '$lib/services/utilities/fetch';
import Storage from '$lib/services/utilities/storage';
import { UpdateStore, themeID, storeUpdate, userAccounts, captchaKey, clearAccountInformation, customersList } from '$lib/services/utilities/stores';
import { device, isProduction } from '$lib/services/utilities/general';
import { collectFingerprint } from '$lib/services/utilities/fingerprint';
import { bbaLoaderComponent } from '../loaders/BBALoader.svelte';
import topPageLoader from '../loaders/topPageLoader';
import clone from 'just-clone';
import { LOCATION_ORIGIN, allowSessionless } from '$lib/services/utilities/urls';
import { getSessionSettings, handleInit } from '$lib/main-shared';
import { load } from 'recaptcha-v3';
import { ModalCreate } from '../modals/modalHandler';
import { accountInformation, route } from '$lib/services/utilities/stores';
import { jumpTo } from '$lib/services/utilities/general';
import { getParam, getAllParams, removeURLQuery } from '$lib/services/utilities/urls';
import { clearPermissions } from '$lib/services/utilities/permissions';
import { goto } from '$app/navigation';
import { page } from '$app/stores';
import { eLoginStates, eLoginStatus } from '$lib/services/misc/types';
import { checkBiometrics, newBiometrics } from '../Settings/services';
import { RecurringModals } from '../modals/recurringModals';
import { sentrySetTag } from '$lib/services/sentry';
import { dateNowUTC } from '$services/utilities/dates';

// let invitationKey = '';
// let reset2faKey = '';

export const storage = new Storage();
const modal = new ModalCreate();
const updateStore = new UpdateStore();
const _RecurringModals = new RecurringModals();

interface PassObj {
	lauc?: string;
	lld?: string;
	switch?: boolean;
}

/* /////// GENERAL SESSION/USER SERVICES /////// */

export const loginStateSwitch = async (state: eLoginStates) => {
	await storeUpdate(LoginInterface, { state: state } as LoginMethods, { replace: false });
};

export const clearSession = async (auto: boolean | string = false) => {
	if (auto == false) {
		storage.deleteCookie('lauc');
	}

	await storeUpdate(userAccounts, undefined);
	await storeUpdate(fetchCache, []);

	storage.remove('sessionSettings');
	storage.remove('getAccounts');
	storage.remove('announcements');
	storage.remove('bbHdr'); // TEMP REMOVE AFTER A MONTH (ANY RELEASE AFTER 10/10/2022)
	storage.remove('logout'); // TEMP REMOVE AFTER A MONTH (ANY RELEASE AFTER 10/10/2022)
	storage.remove('deepCache');

	storage.remove('switchCRecent');
	storage.deleteCookie('mobileMaint'); // temp remove after mobile is polished
	storage.deleteCookie('pwaUpdated');

	userInactivePromptStore.set(false);

	await clearPermissions();
	await clearStores();
};

const clearStores = async () => {
	captchaKey.set('');
	await clearAccountInformation();
};

export const forceuserLogoff = async () => {
	userLogoff({ auto: false, refresh: true, force: true }, 'forceuserLogoff');
};

export type LoginURLObject = {
	url: string;
	params: Record<string, string>;
};

type userLogoffConfig = {
	auto?: boolean | 'expired';
	refresh?: boolean;
	force?: boolean;
	allowPublic?: boolean;
};

export const userLogoff = async (config: userLogoffConfig = { auto: false, refresh: true, force: false, allowPublic: true }, cause?: string) => {
	let _accountInformation = get(accountInformation);
	if (!_accountInformation.isLoggedIn && _accountInformation.loginStatus !== eLoginStatus.chooseCustomer) {
		return;
	}
	console.log('userLogoff 94', JSON.stringify(_accountInformation), JSON.stringify(config), cause);
	const url = location.pathname;
	const _page = get(page);
	const _route = get(route);

	// set defaults
	if (config.auto === undefined) config.auto = false;
	if (config.refresh === undefined) config.refresh = true;
	if (config.force === undefined) config.force = false;
	if (config.allowPublic === undefined) config.allowPublic = true;

	await clearSession(config.auto);
	_accountInformation = get(accountInformation);

	const passObj: PassObj = {};
	if (!config.auto) {
		storage.deleteCookie('lauc');
	} else {
		passObj['lauc'] = storage.getCookie('lauc');
	}
	passObj['lld'] = storage.getCookie('lld');
	passObj['switch'] = false;

	if (config.auto) {
		const preserveSessionAndUrlCookie = `${_accountInformation.cid}-${url}`;
		storage.setCookie('bba_rses', preserveSessionAndUrlCookie, 60 * 60 * 24);
		if (!_page || (_page && _page.route && _page.route.id && _page.route.id.indexOf('(public)') < 0)) {
			storage.setCookie('ral', preserveSessionAndUrlCookie, config.auto === 'expired' ? 60 * 60 * 5 : 60 * 60 * 3);
		}
	}

	await fetch.POSTJSON('usersLogoff', passObj);

	const _allowSessionless = allowSessionless();
	if (config.allowPublic && _allowSessionless) {
		// fullPageLoader(false);
		await bbaLoaderComponent({ open: false, identifier: 'logoff' });
		if (_route.isPublicRoute) return; // PREVENT LOGOUT ON PUBLIC PAGE INVOICE VIEW (CAUSES REDIRECT ISSUES)
	}

	if (_accountInformation && _accountInformation.loginStatus !== eLoginStatus.Success && !config.force && !config.refresh) return;
	await bbaLoaderComponent({ open: true, identifier: 'logoff' });
	// return location.replace('/login?sessionexpired=1');
	if (config.refresh) {
		if (config.auto) {
			if (config.auto === 'expired') {
				location.replace('/login?sessionexpired=1');
			} else {
				location.replace('/login');
			}
		} else {
			if (config.force) {
				location.replace('/login');
			} else {
				location.replace('/login');
			}
		}
	}
	await bbaLoaderComponent({ open: false, identifier: 'logoff' });
};

export const switchUser = async () => {
	// fullPageLoader(true);
	await bbaLoaderComponent({ open: true, identifier: 'switchUser' });
	const passObj: PassObj = {};
	passObj['lauc'] = storage.getCookie('lauc');
	passObj['lld'] = storage.getCookie('lld');
	passObj['switch'] = true;
	const response = await fetch.POSTJSON('usersLogoff', passObj);
	// await storeSessionSettings();
	clearSession();
	// fullPageLoader(false);
	await bbaLoaderComponent({ open: false, identifier: 'switchUser' });
	if (!location.pathname.toLowerCase().startsWith('/login')) {
		location.replace('/login');
		// goto('/login'); // issues with stores clearance, just do full refresh for now
	}
};

export const handleInvite = async (type: string) => {
	const state = getParam('invite');

	if (type == 'login') {
		await loginScreen('login');
		await loginStateSwitch(eLoginStates.Login);
	} else {
		goto(`/register?invite=${state}`);
	}
};

export const runCaptcha = async () => {
	try {
		let _captchaKey = get(captchaKey);
		if (!_captchaKey) {
			const response = await fetch.POSTJSON('getCaptchaKey', {});
			if (response.ok) {
				let res = await response.text();
				_captchaKey = res;
				captchaKey.set(_captchaKey);
			}
		}
		await bbaLoaderComponent({ open: true, identifier: 'runCaptcha' });
		const recaptcha = await load(_captchaKey);
		let token = '';

		token = await recaptcha.execute('login');
		await bbaLoaderComponent({ open: false, identifier: 'runCaptcha' });
		if (!token) {
			_RecurringModals.error({ title: 'Captcha Error', text: `Please try again.`, onCloseRun: () => location.reload() });
		}
		return token;
	} catch (error) {
		_RecurringModals.error({ title: 'Captcha Error', text: `Please try again.`, onCloseRun: () => location.reload() });
	}
};

type StateParams = {
	params: Record<string, string>;
	url: any;
	invite?: any;
};

export const loadState = async (state: StateParams | eLoginStates) => {
	let proceed = true;
	const account = get(accountInformation);
	if ((state as StateParams).params !== undefined) {
		let _state = state as StateParams;
		if (_state.params.invite && _state.url.indexOf('register') <= -1) {
			await userLogoff({ auto: false, refresh: false, force: true }, 'loadState 222');
			await loginScreen('invite');
		} else if (_state.url && _state.url.indexOf('register') > -1) {
			// REGISTER
			await userLogoff({ auto: false, refresh: false }, 'loadState 226');
			await loginScreen('register');
		} else if (_state.params.reset) {
			// PASSWORD RESET
			await loginScreen('login');
			let resetCode = _state.params.reset;
			resetCode = resetCode;
			await loginStateSwitch(eLoginStates.Recover);
			const _LoginInterface = get(LoginInterface);
			_LoginInterface.objects.passResetCode = resetCode;
			await storeUpdate(LoginInterface, _LoginInterface, { replace: true });
		} else if (_state.params.temp) {
			// LOGIN WITH TEMPORARY CREDENTIALS (BY LINK)
			let tempData = _state.params.temp;
			// tempData = encodeURIComponent(tempData);
			tempData = tempData;
			const response = await fetch.POSTJSON('usersTempInfo', tempData);
			if (response && response.ok) {
				await loginScreen('login');
				if (tempData) {
					await loginStateSwitch(eLoginStates.TempPassLink);
				} else {
					await loginStateSwitch(eLoginStates.Login);
				}
			} else {
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
				removeURLQuery('temp');
			}
		} else if (_state.params.reset2fa !== undefined || _state.params.resetq !== undefined) {
			// RESET 2FA BY LINK
			if (account.isLoggedIn) {
				const _Login = new Login();
				await _Login.userLogin();
				if (_state.params.reset2fa) {
					removeURLQuery('reset2fa');
				} else {
					removeURLQuery('resetq');
				}
			} else {
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
			}
			proceed = false;
		} else if (_state.params.getKYC !== undefined) {
			if (account.isLoggedIn) {
				const kyc = new KYC();
				const get = await kyc.getKYC();
				if (get) {
					await loginScreen('kyc'); // load KYC page (user forced kyc not a part of login)
				} else {
					await loginScreen('login');
					await loginStateSwitch(eLoginStates.Login);
				}
			} else {
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
			}
		} else {
			await loginScreen('login');
			await loginStateSwitch(eLoginStates.Login);
		}
	} else {
		let _stateLoginState: eLoginStates = state as eLoginStates;
		if (typeof _stateLoginState === 'number') {
			const currentState = state as eLoginStates;
			await loginScreen('login');
			await loginStateSwitch(_stateLoginState);
		} else {
			// REGULAR LOGIN STATE
			await loginScreen('login');
			await loginStateSwitch(eLoginStates.Login);
		}
	}

	return proceed;
};

export const getCredentials = async () => {
	const response = await fetch.POSTJSONSILENT('getCredentials', {});
	let r;
	if (response.ok) {
		const res = await response.json();
		r = res;
	}

	return r;
};

/* /////// REGISTRATION SERVICES /////// */

const RegisterMethods: any = {
	states: {
		terms: false,
		//register: false,
		registerForm: false,
		activeStep: '',
		regCompleted: false,
		isSubmitting: false
	},
	objects: {
		registerObj: undefined,
		error: undefined,
		modal: undefined
	}
};
export const RegisterInterface = writable(clone(RegisterMethods));
export const registerState = (state: string) => {
	RegisterInterface.update((value) => {
		value.states = { ...RegisterMethods.states };
		value.states[state] = true;
		return value;
	});
};

export class Register {
	// inviteKey: string;
	// registerKey: string;
	passObj: any = {};
	tempID = '';
	email = '';
	fName = '';
	lName = '';
	phoneN = '';
	phoneC = '';
	phoneDetails: any;
	countryCode = '';
	userName = '';
	pass = '';
	passConfirm = '';
	q1 = '';
	q2 = '';
	q3 = '';
	a1 = '';
	a2 = '';
	a3 = '';
	emailCode = '';
	smsCode = '';

	userRegister = async (object?: any) => {
		const _RegisterInterface = get(RegisterInterface);

		// Prevent double submission
		if (_RegisterInterface.states.isSubmitting) {
			return;
		}
		_RegisterInterface.states.isSubmitting = true;
		RegisterInterface.update((value) => (value = _RegisterInterface));

		const params = getAllParams();

		if (object) {
			this.passObj = object;
		}

		if (params.key) {
			this.passObj['registerKey'] = params.key;
		}

		if (this.tempID) {
			this.passObj['tempID'] = this.tempID;
		}
		if (this.phoneDetails) {
			this.passObj['phoneDetails'] = this.phoneDetails;
		}

		if (params.invite) {
			// this.passObj['inviteData'] = encodeURIComponent(params.invite);
			this.passObj['inviteData'] = params.invite;
		}

		const response = await fetch.POSTJSON('usersRegister', this.passObj);
		if (response.ok) {
			_RegisterInterface.objects.registerObj = await response.json();
			RegisterInterface.update((value) => (value = _RegisterInterface));

			if (_RegisterInterface.objects.registerObj.tempID) {
				this.tempID = _RegisterInterface.objects.registerObj.tempID;
			}

			if (_RegisterInterface.objects.registerObj.phoneDetails) {
				this.phoneDetails = _RegisterInterface.objects.registerObj.phoneDetails;
			}

			// REGISTER STEP 1 - TERMS
			if (this.passObj['wizardStep'] == 1) {
				registerState('terms');
			}

			// REGISTER STEP 2 - REGISTER FORM
			if (this.passObj['wizardStep'] == 2) {
				registerState('registerForm');
				_RegisterInterface.states.activeStep = 'user';

				/* prefill fields if available (invite) */
				if (_RegisterInterface.objects.registerObj['emailAddress']) this.email = _RegisterInterface.objects.registerObj['emailAddress'];
				if (_RegisterInterface.objects.registerObj['firstName']) this.fName = _RegisterInterface.objects.registerObj['firstName'];
				if (_RegisterInterface.objects.registerObj['lastName']) this.lName = _RegisterInterface.objects.registerObj['lastName'];
			}

			// VERIFIED REGISTER FORM
			if (this.passObj['wizardStep'] == 3) {
				_RegisterInterface.states.activeStep = 'verification';
			}

			// REGISTRATION COMPLETED // SUCCESS
			if (this.passObj['wizardStep'] == 4) {
				_RegisterInterface.states.registerForm = false;
				_RegisterInterface.states.regCompleted = true;
			}

			_RegisterInterface.states.isSubmitting = false;
			RegisterInterface.update((value) => (value = _RegisterInterface));
		} else {
			const err = (_RegisterInterface.objects.error = await response.json());
			// decide either to take them back to reg step 1 (user info) or step 2 (security questions)
			if (err && err['errors'] && this.passObj['wizardStep'] == 3) {
				let eFirstStep;
				let eSecondStep;
				for (const er of _RegisterInterface.objects.error['errors']) {
					if (er.Value2 == 'q') {
						eSecondStep = true;
					} else {
						eFirstStep = true;
					}
				}
				if (eFirstStep && !eSecondStep) {
					_RegisterInterface.states.activeStep = 'user';
				} else if (!eFirstStep && eSecondStep) {
					_RegisterInterface.states.activeStep = 'security';
				} else {
					_RegisterInterface.states.activeStep = 'user';
				}
			}

			// if error is on first step (terms) // usually invalid invitation key or no register key
			if (this.passObj['wizardStep'] == 1) {
				_RegisterInterface.objects.modal = {
					..._RegisterInterface.objects.modal,
					dispatch: 'reject'
				};
			}

			if (err?.errors[0]?.Value3 == 'InvitationExpired') {
				this.passObj['inviteData'] = undefined;
				goto(`/login`);
			}

			if (!params.invite) {
				_RegisterInterface.objects.modal = {
					..._RegisterInterface.objects.modal,
					dispatch: 'reject'
				};
				setTimeout(() => {
					_RegisterInterface.objects.modal = {
						..._RegisterInterface.objects.modal,
						modalOpen: false,
						modalComponent: undefined
					};
					RegisterInterface.update((value) => (value = _RegisterInterface));
				}, 5000);
			}

			_RegisterInterface.states.isSubmitting = false;
			RegisterInterface.update((value) => (value = _RegisterInterface));
		}
	};

	registerWizardStep = async (step: number) => {
		const regParent = document.getElementById('registerFields');
		if (regParent) regParent.scrollIntoView({ behavior: 'smooth' });
		const _RegisterInterface = get(RegisterInterface);

		if (!_RegisterInterface.states.activeStep && !_RegisterInterface.states.regCompleted && !_RegisterInterface.states.registerForm && !_RegisterInterface.states.terms) {
			_RegisterInterface.states.terms = true;
		}

		if (step == 1) {
			this.passObj['wizardStep'] = 1;
			await this.userRegister();
		}
		if (step == 2) {
			const captcha = await runCaptcha();
			this.passObj['captcha'] = captcha;
			_RegisterInterface.states.activeStep = 'user';
			this.passObj['wizardStep'] = 2;
			await this.userRegister(this.passObj);
		}
		if (step == 3) {
			// SECURITY QUESTIONS
			registerState('registerForm');
			_RegisterInterface.states.activeStep = 'security';
		}
		if (step == 4) {
			// REGISTER SEND
			this.passObj['wizardStep'] = 3;
			this.passObj['emailAddress'] = this.email;
			this.passObj['firstName'] = this.fName;
			this.passObj['lastName'] = this.lName;
			this.passObj['phoneCountry'] = this.countryCode;
			this.passObj['phone'] = this.phoneN;
			this.passObj['username'] = this.userName;
			this.passObj['password'] = this.pass;
			this.passObj['q1'] = this.q1;
			this.passObj['q2'] = this.q2;
			this.passObj['q3'] = this.q3;
			this.passObj['a1'] = this.a1;
			this.passObj['a2'] = this.a2;
			this.passObj['a3'] = this.a3;
			await this.userRegister(this.passObj);
		}
		if (step == 5) {
			// ENTER SMS CODE
			this.passObj['wizardStep'] = 4;
			this.passObj['emailCode'] = this.emailCode;
			this.passObj['smsCode'] = this.smsCode;
			await this.userRegister(this.passObj);
		}

		RegisterInterface.update((value) => (value = _RegisterInterface));

		jumpTo(0);
	};

	stepBack = (step: number) => {
		const regParent = document.getElementById('registerFields');
		if (regParent) regParent.scrollIntoView({ behavior: 'smooth' });

		const _RegisterInterface = get(RegisterInterface);

		if (step == 1) {
			// Back from security questions to user info
			registerState('registerForm');
			_RegisterInterface.states.activeStep = 'user';
			this.passObj['wizardStep'] = 2;
			RegisterInterface.update((value) => (value = _RegisterInterface));
		}

		if (step == 2) {
			// Back from verification to security questions
			registerState('registerForm');
			_RegisterInterface.states.activeStep = 'security';
			this.passObj['wizardStep'] = 3;
			// Clear verification codes since user is going back
			this.emailCode = '';
			this.smsCode = '';
			RegisterInterface.update((value) => (value = _RegisterInterface));
		}

		jumpTo(0);
	};
}

/* /////// LOGIN SERVICES /////// */

class LoginMethods {
	ui = {
		pause2FACountDown: false,
		loginAttempted: false
	};
	screens = {
		login: false,
		register: false,
		kyc: false,
		invite: false
	};
	// states: {
	// 	waiting: false,
	// 	login: false,
	// 	reset: false,
	// 	recover: false,
	// 	tempPassLink: false,
	// 	tempPassConfirm: false,
	// 	enter2fa: false,
	// 	create2fa: false,
	// 	customers: false,
	// 	questions: false,
	// 	kyc_complete: false,
	// 	passResetCode: ''
	// },
	state = eLoginStates.None;
	objects = {
		loginObj: {} as iUsersLoginResult,
		passResetCode: '' as string,
		companyList: undefined as any,
		error: undefined,
		modal: undefined
	};
}

export const LoginInterface = writable(new LoginMethods());
export const loginScreen = async (screen: string) => {
	return await storeUpdate(LoginInterface, { screens: { ...new LoginMethods().screens, [screen]: true } } as LoginMethods, { replace: false });
};

// type tLoginStates = 'waiting' | 'login' | 'reset' | 'recover' | 'tempPassLink' | 'tempPassConfirm' | 'enter2fa' | 'create2fa' | 'customers' | 'questions' | 'kyc_complete' | 'passResetCode';
// export const loginState = (state: tLoginStates) => {
// 	LoginInterface.update((value: any) => {
// 		value.states = { ...LoginMethods.states };
// 		value.states[state] = true;
// 		return value;
// 	});
// };

interface authentication {
	sms?: string;
}

export class Login {
	user = '';
	pass = '';
	fp = '';
	lad = '';
	lld = '';
	lauc = '';
	passObj: any = {};
	q1 = '';
	q2 = '';
	q3 = '';
	a1 = '';
	a2 = '';
	a3 = '';
	rememberDevice = false;
	resetPassEmail = '';
	passResetCode = '';
	user2FACode = '';
	new2FArr = '';
	tempPass = '';
	authentication: authentication = {
		sms: ''
	};

	device = get(device);

	autoLoginRetry = 0;
	userLogin = async (object?: any) => {
		// await new Promise((resolve) => setTimeout(resolve, 1000));

		let _LoginInterface = get(LoginInterface);
		let _account = get(accountInformation);
		const params = getAllParams();

		_LoginInterface.ui.loginAttempted = true;

		topPageLoader({ open: true, lock: true });

		if (object) {
			this.passObj = object;
		}

		if (_LoginInterface.objects.loginObj.status === undefined || _LoginInterface.objects.loginObj.status === eLoginStatus.None) {
			if (this.user && this.pass) {
				this.passObj['userid'] = this.user;
				this.passObj['pass'] = this.pass;
			}
			if (!this.passObj['fingerprint']) {
				await new Promise((resolve) => setTimeout(resolve, 300));
				this.fp = await collectFingerprint();
				let retry = 5;
				while (this.fp === '' && retry > 0) {
					console.log('%csrclibcomponentsLoginservices.ts:909 "waiting for fp"', 'color: #007acc;', 'waiting for fp');
					await new Promise((resolve) => setTimeout(resolve, 100));
					this.fp = await collectFingerprint();
					retry--;
				}
				this.passObj['fingerprint'] = this.fp;
				// this.fp = await collectFingerprint();
				// this.passObj['fingerprint'] = this.fp;
			}
		} else {
			this.passObj['pass'] = undefined;
			this.passObj['fingerprint'] = undefined;
		}

		if (params.invite) {
			// this.passObj['inviteData'] = encodeURIComponent(params.invite);
			this.passObj['inviteData'] = params.invite;
			removeURLQuery('invite');
		}

		this.passObj['twoFArr'] = undefined;
		if (params.reset2fa || this.new2FArr) {
			// this.new2FArr = this.new2FArr ? this.new2FArr : encodeURIComponent(params.reset2fa);
			this.new2FArr = this.new2FArr ? this.new2FArr : params.reset2fa;
			this.passObj['twoFArr'] = this.new2FArr;
			removeURLQuery('reset2fa');
		}

		if (params.resetq) {
			// this.passObj['qr'] = encodeURIComponent(params.resetq);
			this.passObj['qr'] = params.resetq;
			removeURLQuery('resetq');
		}

		// pass lad if exists in storage and is login process
		if (_LoginInterface.screens.login && (storage.getCookie('lad') || this.lad)) {
			this.passObj['lad'] = this.lad ? this.lad : storage.getCookie('lad');
		}
		if (_LoginInterface.screens.login && (storage.getCookie('lld') || this.lld)) {
			this.passObj['lld'] = this.lld ? this.lld : storage.getCookie('lld');
		}
		if (_LoginInterface.screens.login && (storage.getCookie('lauc') || this.lauc)) {
			this.passObj['lauc'] = this.lauc ? this.lauc : storage.getCookie('lauc');
		}

		await new Promise((resolve) => setTimeout(resolve, 300));
		let captcha = await runCaptcha();
		let retry = 5;
		while (captcha === '' && retry > 0) {
			console.log('%csrclibcomponentsLoginservices.ts:909 "waiting for captcha"', 'color: #007acc;', 'waiting for captcha');
			await new Promise((resolve) => setTimeout(resolve, 300));
			captcha = await runCaptcha();
			retry--;
		}
		console.log('%csrclibcomponentsLoginservices.ts:909 "captcha"', 'color: #007acc;', captcha);
		this.passObj['captcha'] = captcha;

		_LoginInterface.ui.pause2FACountDown = false;
		const res = await fetch.POSTJSON('usersLogin', this.passObj, { silent: false });
		if (res.ok) {
			const response: iUsersLoginResult = await res.json();

			_account = get(accountInformation);
			_LoginInterface.objects.loginObj = response;

			// biometrics used instead of password - pass through
			if (this.passObj['biometric'] && (response.status === eLoginStatus.Success || response.status === eLoginStatus.chooseCustomer || response.status === eLoginStatus.needKYC)) {
				await getSessionSettings();
				_account = get(accountInformation);
				await setBiometricsCookie(_account, this.user);
			}

			await storeUpdate(LoginInterface, _LoginInterface, { replace: true });

			this.passObj['captcha'] = undefined;
			this.passObj['biometric'] = undefined;

			// pass lad if received from server response, if no lad, remove it from cookies
			if (_LoginInterface.objects.loginObj['lad']) {
				this.lad = _LoginInterface.objects.loginObj['lad'];
			} else {
				storage.deleteCookie('lad');
			}
			if (!this.passObj['lauc'] && _LoginInterface.objects.loginObj['lauc']) {
				this.lauc = _LoginInterface.objects.loginObj['lauc'];
			}
			if (!this.passObj['lld'] && _LoginInterface.objects.loginObj['lld']) {
				this.lld = _LoginInterface.objects.loginObj['lld'];
			}

			// COMPANY LIST
			if (_LoginInterface.objects.loginObj.status === eLoginStatus.chooseCustomer) {
				await loginStateSwitch(eLoginStates.Customers);
				_LoginInterface.objects.companyList = _LoginInterface.objects.loginObj.data;
				await storeUpdate(customersList, _LoginInterface.objects.companyList, { replace: true });
			}

			// 2FA
			if (_LoginInterface.objects.loginObj.status === eLoginStatus.need2fa) {
				await getSessionSettings();
				_account = get(accountInformation);
				await loginScreen('login');
				if (_LoginInterface.objects.loginObj.data && _LoginInterface.objects.loginObj.data.entryKey) {
					// add this when done testin:  && !loginObj.data.exists
					await loginStateSwitch(eLoginStates.Create2fa);
				} else {
					if (storage.getCookie(`pk_used-${_account.uid}`) || storage.get(`pk_used-${_account.uid}`)) {
						const credentials = await getCredentials();
						if (credentials?.length) {
							await loginStateSwitch(eLoginStates.PasskeyGet);
							await this.sendPasskey();
						} else {
							await loginStateSwitch(eLoginStates.Enter2fa);
							await deleteBiometricsCookie(_account);
						}
					} else {
						await loginStateSwitch(eLoginStates.Enter2fa);
					}
				}
			} else {
				this.new2FArr = '';
			}

			// SECURITY QUESTIONS
			if (_LoginInterface.objects.loginObj.status === eLoginStatus.missingQuestions) {
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Questions);
			}

			// RESET PASSWORD
			if (_LoginInterface.objects.loginObj.status == eLoginStatus.passReset) {
				const query = window ? window.location.search : undefined;
				if (query && query.indexOf('reset=') > -1) {
					await loginStateSwitch(eLoginStates.Recover);
				} else {
					await loginStateSwitch(eLoginStates.forceResetPassword);
				}
				this.pass = '';
			}

			// KYC NEEDED
			if (_LoginInterface.objects.loginObj.status === eLoginStatus.needKYC) {
				await loginScreen('kyc');
				return;
			}

			// TEMP PASS PASSWORD PASSED, NEEDS AUTHENTICATION
			if (this.tempPass && _LoginInterface.objects.loginObj.authentication && !_LoginInterface.objects.loginObj.authentication.success) {
				if (_LoginInterface.objects.loginObj.authentication.sms) {
					await loginStateSwitch(eLoginStates.TempPassConfirm);
					return;
				}
			}

			topPageLoader({ open: false });

			// LOGIN SUCCESSFUL
			if (_LoginInterface.objects.loginObj.status === eLoginStatus.Success) {
				lastActivityTimestamp.set(dateNowUTC());
				console.log('%csrclibcomponentsLoginservices.ts:790 "lastActivityTimestamp"', 'color: #007acc;', get(lastActivityTimestamp));
				await handleInit(); // runs get sessionsettings
				console.log('%csrclibcomponentsLoginservices.ts:790 "login success"', 'color: #007acc;', 'login success');
				if (this.user) {
					storage.setCookie('lun', this.user, 60 * 60 * 24 * 365);
					storage.set('lun', this.user);
				}

				// if (window.location.pathname.toLowerCase().startsWith('/login')) {
				// 	await handleInit(); // runs get sessionsettings
				// }
				console.log('%csrclibcomponentsLoginservices.ts:799 "after handleInit after login success"', 'color: #007acc;', 'after handleInit after login success');
				_account = get(accountInformation);

				/* Sentry Log */
				if (isProduction) {
					sentrySetTag('customername', `${_account.cid} - ${_account.customerName}`);
					sentrySetTag('username', `${_account.uid} - ${_account.firstName}`);
				}
				/* End Sentry Log */

				if (window.location.search.indexOf('getKYC') > -1) {
					await storeUpdate(LoginInterface, _LoginInterface, { replace: true });
					// loadState will check for user logged in so session needs to be checked before
					// loadState(window.location.search); // TODO WHAT IS IT?
					await loadState({ params: getAllParams(true), url: window.location.href });
					return;
				}

				if (_LoginInterface.objects.loginObj['lauc']) {
					storage.setCookie('lauc', _LoginInterface.objects.loginObj['lauc'], 60 * 60 * 24);
				}
				if (_LoginInterface.objects.loginObj['lld']) {
					storage.setCookie('lld', _LoginInterface.objects.loginObj['lld'], 60 * 60 * 24 * 180);
				}
				if (this.rememberDevice && _LoginInterface.objects.loginObj['lad']) {
					storage.setCookie('lad', _LoginInterface.objects.loginObj['lad'], 60 * 60 * 24 * 30);
				}

				let gotoDashboard = true;

				console.log('%csrclibcomponentsLoginservices.ts:818 "loginObj"', 'color: #007acc;', _LoginInterface.objects.loginObj);
				console.log('%csrclibcomponentsLoginservices.ts:833 "gotoDashboard"', 'color: #007acc;', gotoDashboard);

				if (window.location.pathname.toLowerCase().startsWith('/login')) {
					_LoginInterface = new LoginMethods();

					// CHECK PASSKEY OFFER
					if (
						this.device.browserSupport.biometrics &&
						!storage.getCookie(`pk_used-${_account.uid}`) &&
						!storage.get(`pk_used-${_account.uid}`) &&
						!storage.getCookie(`pk_noof-${_account.uid}`) &&
						!storage.get(`pk_noof-${_account.uid}`)
					) {
						console.log('%csrclibcomponentsLoginservices.ts:840 "offer passkey"', 'color: #007acc;', 'offer passkey');
						_LoginInterface.screens.login = true;
						_LoginInterface.state = eLoginStates.PasskeyOffer;
						gotoDashboard = false;
					}

					console.log('%csrclibcomponentsLoginservices.ts:851 "login interface store"', 'color: #007acc;', 'login interface store');

					await storeUpdate(LoginInterface, _LoginInterface, { replace: true });

					/* try recover previous session location or requested path location */
					if (gotoDashboard) {
						console.log('%csrclibcomponentsLoginservices.ts:857 "gotodash"', 'color: #007acc;', 'gotodash');
						return this.gotoDashboard(_account.cid);
					}
				}
			}

			await storeUpdate(LoginInterface, _LoginInterface, { replace: true });
		} else {
			// ERROR HANDLERS
			const err = (_LoginInterface.objects.error = await res.json());
			delete this.passObj['biometric'];
			this.passObj['emailAddress'] = undefined;
			topPageLoader({ open: false });
			// await storeUpdate(LoginInterface, _LoginInterface, { replace: true });

			// INFO HANDLER - NOT AN ERROR! USED FOR PASSWORD RESET
			if (err && err.errors && Array.isArray(err.errors) && err.errors[0] && err.errors[0].ID === 'info') {
				// handle password reset code sent to user // else show error normally
				if (_LoginInterface.state === eLoginStates.Reset) {
					modal.modalProps = { message: true };
					modal.modalOpen = true;
					modal.modalTitle = 'Password Reset Code Sent';
					modal.modalHTML = 'If you have entered a <b>valid email address</b>, check your inbox for a reset code link.';
					modal.create();
				}
			}

			// BAD CAPTCHA ERROR HANDLER
			if (err?.errors && err.errors[0]?.Value3 == 'badCaptcha') {
				const captcha = await runCaptcha();
				this.passObj['captcha'] = captcha;
			} else if (err?.errors && err.errors[0]?.Value3 == 'InvitationExpired') {
				// INVITATION EXPIRATION ERROR HANDLER
				this.passObj['inviteData'] = undefined;
				return goto(`/login`);
			} else if (Array.isArray(err) && err?.[0]?.Value2 == 'browserIdentError' && this.autoLoginRetry === 0) {
				this.autoLoginRetry++;
				this.fp = await collectFingerprint();
				let retry = 5;
				while (this.fp === '' && retry > 0) {
					console.log('%csrclibcomponentsLoginservices.ts:909 "waiting for fp"', 'color: #007acc;', 'waiting for fp');
					await new Promise((resolve) => setTimeout(resolve, 100));
					this.fp = await collectFingerprint();
					retry--;
				}
				this.passObj['fingerprint'] = this.fp;
				return await this.userLogin(this.passObj);
			} else if (err?.errors && err.errors[0]?.Value3 == 'enter2fa') {
				// BAD 2FA ERROR HANDLER
				if (_LoginInterface.state !== eLoginStates.Create2fa) {
					await loginScreen('login');
					await loginStateSwitch(eLoginStates.Enter2fa);
				}
			} else if (Array.isArray(err) && err[0]?.ID == 'abort') {
				// ABORT LOGIN PROCESS, BACK TO LOGIN SCREEN
				await this.resetLoginScreen();
				await userLogoff({ auto: false, refresh: false, force: false }, 'loginMethods.ts 1039');
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
			} else if (Array.isArray(err) && err[0]?.ID == 'critical') {
				await this.resetLoginScreen();
				await userLogoff({ auto: false, refresh: false, force: false }, 'loginMethods.ts 1041');
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
				this.passObj = {};
			} else {
				await this.resetLoginScreen();
				await loginScreen('login');
				await loginStateSwitch(eLoginStates.Login);
				this.passObj = {};
			}
		}
	};

	gotoDashboard = async (cid?: number) => {
		const ral = storage.getCookie('ral');
		console.log('%csrclibcomponentsLoginservices.ts:922 ral', 'color: #007acc;', ral);

		await this.resetLoginScreen();

		if (ral) {
			storage.deleteCookie('ral');
			const ral_cid = ral.split('-')[0];
			const ral_pathname = ral.split('-')[1];
			if (ral && (!cid || (cid && cid === Number(ral_cid)))) {
				location.replace(ral_pathname);
			} else {
				goto('/');
			}
		} else {
			console.log('%csrclibcomponentsLoginservices.ts:931 "goto(/)"', 'color: #007acc;', 'goto(/)');
			goto('/');
		}
	};

	skipPasskeyOffer = async () => {
		const _accountInformation = get(accountInformation);
		storage.setCookie(`pk_noof-${_accountInformation.uid}`, '1', 60 * 60 * 24 * 365);
		storage.set(`pk_noof-${_accountInformation.uid}`, '1');
		this.gotoDashboard();
	};

	createPasskey = async () => {
		const passkey = await newBiometrics();
		const _accountInformation = get(accountInformation);

		if (passkey && passkey.status === 'ok') {
			await storeUpdate(LoginInterface, { state: eLoginStates.PasskeyCreateSuccessful } as LoginMethods, { replace: false });
			await setBiometricsCookie(_accountInformation, this.user);

			await loginScreen('login');
			await loginStateSwitch(eLoginStates.PasskeyCreateSuccessful);
		}
	};

	resetLoginScreen = async () => {
		return await storeUpdate(LoginInterface, new LoginMethods(), { replace: true });
	};

	waitingUI = async () => {
		const _LoginInterface = get(LoginInterface);
		await loginStateSwitch(eLoginStates.Waiting);
	};

	submit2FA = async () => {
		updateStore.store = LoginInterface;
		updateStore.object = 'ui.pause2FACountDown';
		updateStore.value = true;
		updateStore.update();

		this.passObj['twoFA'] = this.user2FACode;
		await this.userLogin(this.passObj);
		delete this.passObj['twoFA'];
	};

	tempPassSubmitNew = async (confirm: boolean) => {
		const query = window ? window.location.search : undefined;
		const tempData = query?.split('temp=')[1];
		const passObj: any = {};
		if (tempData) {
			if (!confirm) {
				passObj['authentication'] = {};
			} else {
				passObj['authentication'] = this.authentication;
				removeURLQuery('temp');
			}
			passObj['tempData'] = tempData;
			passObj['tempPass'] = this.tempPass;
			const request = await this.userLogin(passObj);
			// this.tempPass = ""
			passObj['tempData'] = undefined;
			passObj['tempPass'] = undefined;
			this.authentication.sms = '';
		} else {
			passObj['passn'] = this.tempPass;
			const request = await this.userLogin(passObj);
		}
	};

	cancelLogin = async () => {
		const query = window ? window.location.search : undefined;
		if (query && query.indexOf('temp=') > -1) {
			removeURLQuery('temp');
		}
		if (query && query.indexOf('reset=') > -1) {
			removeURLQuery('reset');
		}

		const ss: Session.sessionSettingsResult | undefined = await getSessionSettings();
		if (!ss) {
			return;
		}
		if (ss.captchaNeeded) {
			const captcha = await runCaptcha();
			this.passObj['captcha'] = captcha;
			console.log('captcha reloaded');
		}

		if (ss.isLoggedIn && ss.loginStatus === eLoginStatus.Success && ss.systemState === 1) {
			goto('/');
			return;
		}

		await userLogoff({ auto: false }, 'cancelLogin');

		const _LoginInterface = get(LoginInterface);
		_LoginInterface.objects.loginObj = {} as iUsersLoginResult;
		await storeUpdate(LoginInterface, _LoginInterface, { replace: true });
		await loginScreen('login');
		await loginStateSwitch(eLoginStates.Login);
	};

	selectCustomer = async (id: string) => {
		console.log('%csrclibcomponentsLoginservices.ts:1007 "run select customer"', 'color: #007acc;', 'run select customer');
		await loginStateSwitch(eLoginStates.Waiting);
		this.passObj['customerID'] = id;
		await this.userLogin(this.passObj);
	};

	customerPin = async (pin: boolean, item: number, id: string) => {
		event?.preventDefault();
		event?.stopPropagation();
		const _LoginInterface = get(LoginInterface);
		const cList = _LoginInterface.objects.companyList;
		if (pin) {
			cList['pinned'].push(cList['notpinned'][item]);
			cList['notpinned'].splice(item, 1);
		} else {
			cList['notpinned'].push(cList['pinned'][item]);
			cList['pinned'].splice(item, 1);
			cList['notpinned'].sort(function (a: any, b: any) {
				if (a.name < b.name) {
					return -1;
				}
				if (a.name > b.name) {
					return 1;
				}
				return 0;
			});
		}
		await fetch.POSTJSONSILENT('saveCustomerPin', { id: id, pinned: pin });
		_LoginInterface.objects.companyList = cList;
		await storeUpdate(LoginInterface, _LoginInterface, { replace: true });
	};

	submitSecQ = async () => {
		this.passObj['q1'] = this.q1;
		this.passObj['q2'] = this.q2;
		this.passObj['q3'] = this.q3;
		this.passObj['a1'] = this.a1;
		this.passObj['a2'] = this.a2;
		this.passObj['a3'] = this.a3;
		await this.userLogin(this.passObj);
		delete this.passObj['q1'], this.passObj['q2'], this.passObj['q3'], this.passObj['a1'], this.passObj['a2'], this.passObj['a3'];
	};

	requestPassResetCode = async () => {
		this.passObj['emailAddress'] = this.resetPassEmail;
		storage.remove('sid');
		storage.deleteCookie('sid');
		const captcha = await runCaptcha();
		this.passObj['captcha'] = captcha;
		this.userLogin(this.passObj);
	};

	submitNewPassword = async () => {
		const _LoginInterface = get(LoginInterface);
		this.passObj['passr'] = _LoginInterface.objects.passResetCode;
		this.passObj['passn'] = this.pass;

		await this.userLogin(this.passObj);
	};

	loginUserNameIsEmailError = () => {
		modal.modalKind = 'error';
		modal.modalOpen = true;
		modal.modalTitle = 'Username cannot be email address';
		modal.create();
	};

	sendPasskey = async (userName?) => {
		// TODO: Firefox biometrics pass sometimes errors with CredentialContainer request is not allowed
		try {
			let _LoginInterface = get(LoginInterface);
			_LoginInterface.ui.loginAttempted = true; // pwa won't auto update and reload if login is already ongoing
			await storeUpdate(LoginInterface, _LoginInterface, { replace: true });

			const _checkBiometrics = await checkBiometrics(false);
			console.log(_checkBiometrics);
			if (userName) {
				this.passObj['userid'] = userName;
			}
			this.passObj['biometric'] = _checkBiometrics;
			this.userLogin(this.passObj);
		} catch (error) {
			console.log(error);
		}
	};

	passkeysNotAvailable = async () => {
		const _accountInformation = get(accountInformation);
		await deleteBiometricsCookie(_accountInformation);
		await loginStateSwitch(eLoginStates.Enter2fa);
	};

	linkExistingPasskey = async () => {
		const credentials = await getCredentials();
		let r;
		if (credentials?.length) {
			r = await this.sendPasskey();
		}
		return r;
	};

	checkExistingPasskeys = async () => {
		debugger;
		const checkCredentials = await checkBiometrics(true);
		const _accountInformation = get(accountInformation);
		if (checkCredentials && checkCredentials.status === 'ok') {
			await setBiometricsCookie(_accountInformation);
			await loginStateSwitch(eLoginStates.PasskeyCreateSuccessful);
		}
	};
}

/* /////// KYC SERVICES /////// */

export const KYCMethods: any = {
	states: {
		information: false,
		identity: false,
		kycComplete: false,
		activeStep: '',
		preStep: true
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
		sumsubLoaded: false
	}
};
export const KYCInterface = writable(clone(KYCMethods));

export class KYC {
	passObj: any = {};
	kycObj: any = {};

	getKYC = async () => {
		const res = await fetch.POSTJSON('usersGetKYC', {});
		if (res.ok) {
			const _LoginInterface = get(LoginInterface);
			_LoginInterface.objects.loginObj = await res.json();
			await storeUpdate(LoginInterface, _LoginInterface, { replace: true });

			return true;
		} else {
			return false;
		}
	};

	saveKYC = async () => {
		const _KYCInterface = get(KYCInterface);

		if (_KYCInterface.objects.kycDataNew) {
			this.passObj = _KYCInterface.objects.kycDataNew;
		}

		// upload business documents before submitting kyc form if business kyc
		if (_KYCInterface.objects.businessDocuments || _KYCInterface.objects.EINDocument) {
			if (_KYCInterface.objects.businessDocuments && _KYCInterface.objects.businessDocuments.accepted && _KYCInterface.objects.businessDocuments.accepted.FILES) {
				for (let i = 0; i < _KYCInterface.objects.businessDocuments.accepted.FILES.event.target.files.length; i++) {
					const data: any = await new FormData();
					data.append('file', _KYCInterface.objects.businessDocuments.accepted.FILES.event.target.files[i]);
					data.append('type', '5');
					const upload = await fetch.POSTFILE('SaveKYCdoc', data);
				}
			}

			if (_KYCInterface.objects.EINDocument && _KYCInterface.objects.EINDocument.accepted && _KYCInterface.objects.EINDocument.accepted.FILES) {
				for (let i = 0; i < _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files.length; i++) {
					const data: any = await new FormData();
					data.append('file', _KYCInterface.objects.EINDocument.accepted.FILES.event.target.files[i]);
					data.append('type', '4');
					const upload = await fetch.POSTFILE('SaveKYCdoc', data);
				}
			}
		}

		const response = await fetch.POSTJSON('saveKYC', this.passObj);
		if (response.ok) {
			this.kycObj = await response.json();
			_KYCInterface.objects.kycDataNew = this.kycObj;
			//KYCInterface.update(value => value = _KYCInterface);

			if (this.kycObj['data']) {
				_KYCInterface.objects.kycDataNew = this.kycObj['data'];
			}

			if (_KYCInterface.objects.kycData && _KYCInterface.objects.kycData.sumSubToken && _KYCInterface.objects.kycData.kycMode == 'user') {
				this.wizardStep(2);
			}

			// if Business - skip sumsub (for now) and show thank you
			if (_KYCInterface.objects.kycData && _KYCInterface.objects.kycData.kycMode != 'user') {
				storage.setCookie('kycSubmitted', '1', 60 * 60 * 4);
				_KYCInterface.states.kycComplete = true;
			}

			KYCInterface.update((value) => (value = _KYCInterface));
		} else {
			_KYCInterface.objects.modal.modalData = await response.json();
		}
	};

	wizardStep = async (step: number) => {
		const _KYCInterface = get(KYCInterface);

		// skip step 1 if all data filled
		if (step == 1) {
			const storedKYCData = _KYCInterface.objects.kycData;
			if (
				storedKYCData.kycMode == 'user' &&
				storedKYCData.firstName &&
				storedKYCData.lastName &&
				storedKYCData.mobile &&
				storedKYCData.emailAddress &&
				storedKYCData.dob &&
				!storedKYCData.dob.startsWith('000') &&
				storedKYCData.countryCode &&
				storedKYCData.address1 &&
				storedKYCData.city &&
				storedKYCData.state &&
				storedKYCData.postalCode
			) {
				step = 2;
			}
		}

		if (step == 1) {
			_KYCInterface.states.activeStep = 'information';
			KYCInterface.update((value) => (value = _KYCInterface));
			await this.checkDocuments(_KYCInterface);
		} else if (step == 2) {
			_KYCInterface.states.activeStep = 'identity';
			KYCInterface.update((value) => (value = _KYCInterface));
			setTimeout(async () => {
				await this.launchWebSdk(); // yangqs remove parameter: _KYCInterface.objects.kycData.sumSubFlow
				// this.launchWebSdk("dev-test");
			}, 200);
		}
	};

	checkDocuments = async (data: any) => {
		const kycData = data.objects.kycData;
		if (kycData && kycData.documents) {
			const businessDocs: string[] = [];
			const einDocs: string[] = [];
			for (const doc of kycData.documents) {
				if (doc.Value == '5') {
					businessDocs.push(doc);
				} else if (doc.Value == '4') {
					einDocs.push(doc);
				}
			}

			if (businessDocs.length > 0) {
				data.objects.businessDocuments = { accepted: businessDocs };
			}
			if (einDocs.length > 0) {
				data.objects.EINDocument = { accepted: einDocs };
			}

			KYCInterface.update((value) => (value = data));
		}
	};

	launchWebSdk = async () => {
		// yangqs remove parameter: name
		const _KYCInterface = get(KYCInterface);
		const _themeID = get(themeID);

		let snsWebSdk: any;
		await import('@sumsub/websdk').then((component) => {
			snsWebSdk = component.default;
		});
		const accessToken = _KYCInterface.objects.kycData.sumSubToken;
		if (accessToken != '' && accessToken != 'ERROR') {
			// let snsWebSdkInstance = snsWebSdk
			// 	.Builder(_KYCInterface.objects.kycData.sumSubURL, name)
			// 	.withAccessToken(accessToken, () => {
			// 		// EXPIRATION HANDLER
			// 		/* generate a new token and launch WebSDK again */
			// 	})
			// 	.withConf({
			// 		lang: 'en',
			// 		uiConf: {
			// 			customCss: LOCATION_ORIGIN + `/assets/ContentTheme/${_themeID}/sumsub-theme.css`,
			// 		},
			// 		onMessage: (type, payload) => {
			// 			console.log('WebSDK onMessage', type, payload);
			// 			if (type == 'idCheck.onApplicantLoaded') {
			// 				setTimeout(() => {
			// 					_KYCInterface.objects.sumsubLoaded = true;
			// 					KYCInterface.update((value) => (value = _KYCInterface));
			// 					let panel = document.querySelector('#sumSubPanel');
			// 					if (panel) panel.classList.remove('loadingBlock');
			// 					if (panel) panel.classList.add('initialized');
			// 				}, 500);
			// 			}

			// 			if (type == 'idCheck.onStepInitiated') {
			// 				scrollTo(0);
			// 			}

			// 			let status = '';
			// 			let reviewResult = undefined;
			// 			if (typeof type != 'undefined' && type == 'idCheck.applicantStatus') {
			// 				status = payload.reviewStatus;
			// 				reviewResult = payload.reviewResult;
			// 			}

			// 			if (payload) {
			// 				console.log(JSON.stringify(payload));
			// 			}

			// 			if (reviewResult) {
			// 				console.log(JSON.stringify(reviewResult));
			// 			}
			// 			if (status) {
			// 				console.log(status);
			// 			}

			// 			if (status == 'pending' || status == 'completed') {
			// 				/* show thank you */
			// 				if (reviewResult && reviewResult.reviewRejectType) return false;

			// 				storage.setCookie('kycSubmitted', '1', 60 * 60 * 24);
			// 				_KYCInterface.states.kycComplete = true;
			// 				KYCInterface.update((value) => (value = _KYCInterface));
			// 			}
			// 		},
			// 		onError: (error) => {
			// 			console.log('WebSDK onError', error);
			// 		},
			// 	})
			// 	.withOptions({ addViewportTag: false, adaptIframeHeight: true })
			// 	.build();
			// snsWebSdkInstance.launch('#sumSubPanel');

			const snsWebSdkInstance = snsWebSdk
				?.init(
					accessToken,
					// token update callback, must return Promise
					() => this.getNewAccessToken()
				)
				.withConf({
					lang: 'en',
					uiConf: {
						customCss: LOCATION_ORIGIN + `/assets/ContentTheme/${_themeID}/sumsub-theme.css`
					}
				})
				.on('idCheck.onApplicantLoaded', () => {
					setTimeout(() => {
						_KYCInterface.objects.sumsubLoaded = true;
						KYCInterface.update((value) => (value = _KYCInterface));
						const panel = document.querySelector('#sumSubPanel');
						if (panel) panel.classList.remove('loadingBlock');
						if (panel) panel.classList.add('initialized');
					}, 500);
				})
				.on('idCheck.onStepInitiated', () => {
					jumpTo(0);
				})
				.on('idCheck.applicantStatus', (payload: any) => {
					let status = '';
					let reviewResult: any = undefined;
					status = payload.reviewStatus;
					reviewResult = payload.reviewResult;

					if (status == 'pending' || status == 'completed') {
						/* show thank you */
						if (reviewResult && reviewResult.reviewRejectType) return false;

						storage.setCookie('kycSubmitted', '1', 60 * 60 * 4);
						_KYCInterface.states.kycComplete = true;
						KYCInterface.update((value) => (value = _KYCInterface));
					}
				})
				.on('idCheck.onError', (error: any) => {
					console.log('onError', error);
				})
				.withOptions({ addViewportTag: false, adaptIframeHeight: true })
				.build();
			snsWebSdkInstance.launch('#sumSubPanel');
		}
	};
	getNewAccessToken = async () => {
		const _KYCInterface = get(KYCInterface);
		const accessToken = _KYCInterface.objects.kycData.sumSubToken;
		return Promise.resolve(accessToken); // get a new token from your backend
	};

	handleFilesSelect = async (event: any, type: number) => {
		const _KYCInterface = get(KYCInterface);
		const ev = event.detail;
		const { acceptedFiles, fileRejections } = event.detail;

		const files: any = {
			accepted: undefined,
			rejected: undefined
		};

		if (type == 5 && _KYCInterface.objects.businessDocuments && _KYCInterface.objects.businessDocuments.accepted) {
			files.accepted = _KYCInterface.objects.businessDocuments.accepted;
		} else if (type == 4 && _KYCInterface.objects.EINDocument && _KYCInterface.objects.EINDocument.accepted) {
			files.accepted = _KYCInterface.objects.EINDocument.accepted;
		}

		if (files && files.accepted) {
			files.accepted = [...files.accepted, ...acceptedFiles];
		} else {
			files.accepted = [...acceptedFiles];
		}
		if (files.accepted) {
			let f;
			if (ev.event.target.nodeName != 'INPUT') {
				f = ev.event.target.querySelector('INPUT').files;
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

		if (type == 5) {
			_KYCInterface.objects.businessDocuments = files;
		} else {
			_KYCInterface.objects.EINDocument = files;
		}

		console.log(_KYCInterface);
		KYCInterface.update((value) => (value = _KYCInterface));
	};

	handleRemoveFile = (index: number, type: number) => {
		const _KYCInterface = get(KYCInterface);
		const files = type == 5 ? _KYCInterface.objects.businessDocuments : _KYCInterface.objects.EINDocument;

		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];

		if (type == 5) {
			_KYCInterface.objects.businessDocuments = files;
		} else {
			_KYCInterface.objects.EINDocument = files;
		}

		KYCInterface.update((value) => (value = _KYCInterface));
	};
}

export const setBiometricsCookie = async (account?: Partial<Session.sessionSettingsResult>, userName?: string) => {
	if (!account) {
		account = get(accountInformation);
	}
	if (userName) {
		storage.setCookie('lun', userName, 60 * 60 * 24 * 365);
		storage.set('lun', userName);
	}

	storage.setCookie(`pk_used-${account.uid}`, '1', 60 * 60 * 24 * 365);
	storage.set(`pk_used-${account.uid}`, '1');
};

export const deleteBiometricsCookie = async (account?: Partial<Session.sessionSettingsResult>, userName?: string) => {
	if (!account) {
		account = get(accountInformation);
	}
	storage.remove(`pk_used-${account.uid}`);
	storage.deleteCookie(`pk_used-${account.uid}`);
};
