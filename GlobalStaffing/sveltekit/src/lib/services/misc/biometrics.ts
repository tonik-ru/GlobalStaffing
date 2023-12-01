// import { domains } from '$lib/services/misc/themes';
import { themeID, accountInformation, domains } from '$lib/services/utilities/stores';
import fetch from '../utilities/fetch';
import { get } from 'svelte/store';

export const createBiometric = async () => {
	if (typeof window === 'undefined') return;
	const _domains = get(domains);
	if (window.PublicKeyCredential) {
		const _themeID = get(themeID);
		const _accountInformation = get(accountInformation);
		const activeTheme = _domains.find((i) => i.id === _themeID) ?? { id: 2, name: '', domain: '' };
		const uid_buffer = new Int32Array([_accountInformation.uid]).buffer;

		// Get the challenge from your server
		const challengeString = await fetchChallengeFromServer();
		if (challengeString === '') return;

		// const domainSubset = activeTheme.domain.split('.').slice(-2).join('.');
		const domainSubset = 'localhost';
		debugger;
		const options: CredentialCreationOptions = {
			publicKey: {
				rp: { id: domainSubset, name: activeTheme.name },
				user: { id: uid_buffer, name: _accountInformation.emailAddress, displayName: _accountInformation.firstName },
				challenge: Uint8Array.from(challengeString, (c) => c.charCodeAt(0)),
				pubKeyCredParams: [{ type: 'public-key', alg: -7 }]
			}
		};

		try {
			const credential = await navigator.credentials.create(options);
			debugger;
			// Send this credential object back to your server for verification
			const response = await sendCredentialToServer(credential);
			if (response.ok) {
				// Successfully authenticated with biometrics
			} else {
				// Handle failure
			}
		} catch (err) {
			// Handle errors such as cancellation by the user
			alert(err);
			console.error(err);
		}
	} else {
		// wah-wah, back to passwords for you
	}
};

// Replace these functions with actual implementations to interact with your server
async function fetchChallengeFromServer() {
	let challenge = '';
	const response = await fetch.GET('getUniqueID');
	if (response.ok) {
		challenge = await response.text();
	}
	return challenge;
	// Fetch a challenge from your server
}

async function sendCredentialToServer(credential) {
	return { ok: true };
	// Send the credential to your server for verification
}
