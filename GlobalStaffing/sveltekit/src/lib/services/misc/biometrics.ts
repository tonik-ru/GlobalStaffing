// import { domains } from '$lib/services/misc/themes';
import { themeID, accountInformation, domains } from '$lib/services/utilities/stores';
import fetch from '../utilities/fetch';
import { get } from 'svelte/store';
import { device } from '../utilities/general';
import { base64StringToArrayBuffer, arrayBufferToBase64 } from '$lib/services/utilities/converter';

type MakeCredentialOptionsInput = {
	attType: 'none' | 'direct' | 'indirect';
	authType: '' | 'platform' | 'cross-platform';
	userVerification: 'required' | 'preferred' | 'discouraged';
};

type CredentialOptions = {
	rp: {
		id: string;
		name: string | null;
	};
	user: {
		name: string;
		id: string | ArrayBuffer;
		displayName: string;
	};
	challenge: string | ArrayBuffer;
	pubKeyCredParams: {
		type: 'public-key';
		alg: number;
	}[];
	timeout: number;
	attestation: string;
	authenticatorSelection: {
		authenticatorAttachment: string | undefined;
		requireResidentKey: boolean;
		userVerification: string;
	};
	excludeCredentials: Array<any>; // Specify the type if known
	extensions: AuthenticationExtensionsClientOutputs;
	status: string;
	errorMessage: string;
};

export type PublicKeyCredentialResponse = {
	id: string;
	rawId: ArrayBuffer | string;
	type: 'public-key';
	authenticatorAttachment: 'platform' | 'cross-platform' | 'internal';
	response: {
		attestationObject: ArrayBuffer | string;
		clientDataJSON: ArrayBuffer | string;
		authenticatorData: ArrayBuffer | string;
		signature: ArrayBuffer | string;
		userHandle: ArrayBuffer | string;
	};
	getClientExtensionResults(): AuthenticationExtensionsClientOutputs;
};

type AuthenticationOptions = {
	challenge: string;
	timeout: number;
	rpId: string;
	allowCredentials: any[]; // Specify a more detailed type if you know the structure of credentials
	userVerification: 'discouraged';
	extensions: AuthenticationExtensionsClientOutputs;
	status: 'ok';
	errorMessage: string;
};

type MakeAssertionPayload = {
	id: string; // byte[] in C# is base64 string in TypeScript
	rawId: string; // byte[] in C# is base64 string in TypeScript
	response: AssertionResponse;
	type: PublicKeyCredentialType | null; // Assuming PublicKeyCredentialType is an enum or string type
	extensions: AuthenticationExtensionsClientOutputs; // Define this type based on its structure
};

type AssertionResponse = {
	authenticatorData: string; // byte[] in C# is base64 string in TypeScript
	signature: string; // byte[] in C# is base64 string in TypeScript
	clientDataJson: string; // byte[] in C# is base64 string in TypeScript
	userHandle: string | null; // byte[] in C# is base64 string in TypeScript, can be null
};

export const makeCredentialOptions = async (MakeCredentialOptionsInput: MakeCredentialOptionsInput) => {
	const response = await fetch.POSTJSON('makeCredentialOptions', MakeCredentialOptionsInput);
	let mcoReturn = {} as CredentialOptions;
	if (response.ok) {
		const res = await response.json();
		mcoReturn = res;
	}
	return mcoReturn;
};

export const makeCredential = async (mcOptions: PublicKeyCredentialResponse) => {
	const _device = get(device);
	const deviceBiometricResponse = {} as PublicKeyCredentialResponse;
	deviceBiometricResponse.id = mcOptions.id;
	deviceBiometricResponse.rawId = arrayBufferToBase64(new Uint8Array(mcOptions.rawId as ArrayBuffer));
	deviceBiometricResponse.type = mcOptions.type;
	deviceBiometricResponse.response = {} as PublicKeyCredentialResponse['response'];
	deviceBiometricResponse.response.attestationObject = arrayBufferToBase64(new Uint8Array(mcOptions.response.attestationObject as ArrayBuffer));
	deviceBiometricResponse.response.clientDataJSON = arrayBufferToBase64(new Uint8Array(mcOptions.response.clientDataJSON as ArrayBuffer));

	let name = _device.UAParse.browser.name + ' on ' + _device.UAParse.os.name;

	const response = await fetch.POSTJSON('makeCredential', { name: name, attestationResponse: deviceBiometricResponse });
	let mcCredentials = {};
	if (response.ok) {
		const res = await response.json();
		mcCredentials = res;
	}
	return mcCredentials;
};

export const makeAssertionPayload = async (assertOptions: AuthenticationOptions, getBiometric: PublicKeyCredentialResponse) => {
	const assertOptionsPayload = {} as MakeAssertionPayload;
	assertOptionsPayload.id = getBiometric.id;
	assertOptionsPayload.rawId = arrayBufferToBase64(new Uint8Array(getBiometric.rawId as ArrayBuffer));
	assertOptionsPayload.type = getBiometric.type;
	assertOptionsPayload.extensions = getBiometric.getClientExtensionResults();
	assertOptionsPayload.response = {} as AssertionResponse;
	assertOptionsPayload.response.clientDataJson = arrayBufferToBase64(new Uint8Array(getBiometric.response.clientDataJSON as ArrayBuffer));
	assertOptionsPayload.response.authenticatorData = arrayBufferToBase64(new Uint8Array(getBiometric.response.authenticatorData as ArrayBuffer));
	assertOptionsPayload.response.signature = arrayBufferToBase64(new Uint8Array(getBiometric.response.signature as ArrayBuffer));
	assertOptionsPayload.response.userHandle = arrayBufferToBase64(new Uint8Array(getBiometric.response.userHandle as ArrayBuffer));
	return assertOptionsPayload;
};

export const makeAssertion = async (assertOptions: AuthenticationOptions, getBiometric: PublicKeyCredentialResponse) => {
	const assertOptionsPayload = await makeAssertionPayload(assertOptions, getBiometric);
	const response = await fetch.POSTJSON('makeAssertion', assertOptionsPayload);
	let r;
	if (response.ok) {
		const res = await response.json();
		r = res;
	}
	return r;
};

export const assertionOptions = async () => {
	const response = await fetch.POSTJSON('assertionOptions');
	let assertOptions = {} as AuthenticationOptions;
	if (response.ok) {
		const res = await response.json();
		assertOptions = res;
	}
	return assertOptions;
};

export const createBiometric = async (mcCredentials: CredentialOptions) => {
	if (typeof window === 'undefined') return;
	if (window.PublicKeyCredential) {
		let creds: PublicKeyCredentialCreationOptions = mcCredentials as PublicKeyCredentialCreationOptions;
		if (!creds.authenticatorSelection) creds.authenticatorSelection = {} as AuthenticatorSelectionCriteria;
		creds.authenticatorSelection.authenticatorAttachment = undefined;
		creds.challenge = base64StringToArrayBuffer(mcCredentials.challenge);
		creds.user.id = base64StringToArrayBuffer(mcCredentials.user.id);
		creds.excludeCredentials = mcCredentials.excludeCredentials.map((c) => {
			c.id = base64StringToArrayBuffer(c.id);
			return c;
		});
		const credential = (await navigator.credentials.create({
			publicKey: creds
		})) as PublicKeyCredentialResponse;
		return credential;
	} else {
		return undefined; // no password possible
	}
};

export const getBiometric = async (assertionOptions: AuthenticationOptions) => {
	if (typeof window === 'undefined') return {} as PublicKeyCredentialResponse;
	if (window.PublicKeyCredential) {
		const options: CredentialRequestOptions = {
			publicKey: {
				challenge: base64StringToArrayBuffer(assertionOptions.challenge),
				allowCredentials: assertionOptions.allowCredentials,
				userVerification: 'required'
			}
		};
		const credential = (await navigator.credentials.get(options)) as PublicKeyCredentialResponse;
		return credential;
	} else {
		return {} as PublicKeyCredentialResponse;
		// wah-wah, back to passwords for you
	}
};
