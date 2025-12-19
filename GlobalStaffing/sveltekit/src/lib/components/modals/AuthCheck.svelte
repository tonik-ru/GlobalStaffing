<script lang="ts">
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { Input, ModalHandler, Button, Countdown, Link, Modal } from '$lib/services/elements';
	import Storage from '$lib/services/utilities/storage';
	import { Regex } from '$lib/services/utilities/regex';
	import { device } from '$lib/services/utilities/general';
	import { getCredentials } from '../Login/services';
	import { newBiometrics, checkBiometrics } from '../Settings/services';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { setBiometricsCookie } from '../Login/services';

	import ModularPasskey from '../Login/components/Modular-Passkey.svelte';

	const dispatch = createEventDispatcher();

	// Only used with AuthGloba.svelte component
	export let isGlobalAuth = false;
	export let globalAuthPayload = {} as iUserAuthenticationInput;
	export let globalAuthResponse = {} as iUserAuthenticationResult;

	// Regular AuthCheck.svelte component
	export let data: any = undefined;

	// Used with both Auth and Global
	export let open = false;
	export let width = 430;
	export let note = '';

	let storage = new Storage();

	let authentication: any = {};
	let message = 'Please enter ';
	let answers: any = {};
	let userAgreement = false;
	let pauseCountDowns = false;

	let passkeyAvailable = false;

	onMount(async () => {
		if (isGlobalAuth) {
			data = globalAuthResponse;
		}

		pauseCountDowns = false;

		if (storage.getCookie('fiatBankAgreement') == '1') {
			userAgreement = true;
		}

		if (data) {
			if (userAgreement && !data.agreement) {
				data.agreement = true;
			}
			if (data.twoFA) {
				message += 'Two-factor authentication code, ';
			}
			if (data.email) {
				message += 'Email verification code, ';
			}
			if (data.pass) {
				message += 'Your Password, ';
			}
			if (data.sms) {
				message += 'SMS verification code, ';
			}
			if (data.question) {
				message += 'Security questions answers, ';
			}
			message = message.slice(0, -2);
		}

		if (!data.pass && !data.question && $device.browserSupport.biometrics && (storage.getCookie(`pk_used-${$accountInformation.uid}`) || storage.get(`pk_used-${$accountInformation.uid}`))) {
			const credentials = await getCredentials();
			passkeyAvailable = credentials.length ? true : false;
			if (passkeyAvailable) {
				await sendPasskey();
			}
		}
	});

	onDestroy(() => {
		userAgreement = false;
		passkeyAvailable = false;
		sendPasskeyModal = false;
		createPasskeyModal = false;
	});

	const handleAuthReturn = () => {
		pauseCountDowns = true;

		authentication = { ...authentication, ...answers };
		if (isGlobalAuth) {
			globalAuthPayload = authentication;
		} else {
			data = authentication;
		}
		dispatch('submit');
	};

	const handleAgreement = () => {
		userAgreement = true;
		storage.setCookie('fiatBankAgreement', '1', 60 * 60 * 24 * 30);
		authentication.agreement = true;
		handleAuthReturn();
	};

	const rejectAgreement = () => {
		userAgreement = true;
		storage.deleteCookie('fiatBankAgreement');
	};

	const browserClipboardReadSupport = navigator && navigator.clipboard && navigator.clipboard.read !== undefined ? true : false;
	const autoClipboardFAGrab = async () => {
		const clipboardContents = await navigator.clipboard.readText();
		if (clipboardContents && clipboardContents.length === 6) {
			authentication.twoFA = clipboardContents;
		}
	};

	let createPasskeyModal = false;
	let sendPasskeyModal = false;

	const createPasskey = async () => {
		createPasskeyModal = true;
		const passkey = await newBiometrics();
		if (passkey && passkey.status === 'ok') {
			await setBiometricsCookie($accountInformation);
			createPasskeyModal = false;
			await sendPasskey();
		}
	};

	const sendPasskey = async () => {
		sendPasskeyModal = true;
		debugger;
		const passkey = await checkBiometrics(false);
		if (passkey) {
			answers.biometric = passkey;

			authentication = { ...authentication, ...answers };
			if (isGlobalAuth) {
				globalAuthPayload = authentication;
			} else {
				data = authentication;
			}
			dispatch('submit');
		}

		sendPasskeyModal = false;

		open = false;
	};

	const handleNoPasskeys = async () => {
		sendPasskeyModal = false;
		storage.deleteCookie(`pk_used-${$accountInformation.uid}`);
		storage.remove(`pk_used-${$accountInformation.uid}`);
	};
</script>

{#if data && open}
	{#if data.agreementContent && !data.agreement}
		<ModalHandler
			bind:open
			actionText="Agree & Continue"
			closeButtonText="Reject"
			kind="crystal"
			widget
			icon="/app/2fa-icon.svg"
			iconSize={45}
			title="Agreement Confirmation Required"
			width={800}
			componentClass="text-center"
			keepOpen={false}
			validate
			differentiateCloseClick
			on:clickclose={rejectAgreement}
			on:close
			on:submit={handleAgreement}
			{...$$restProps}
		>
			<div class="overflow-y-a db w-full! text-left" style="max-height:40vh;">
				{data.agreementContent}
			</div>
		</ModalHandler>
	{:else}
		<ModalHandler
			bind:open
			actionText="Confirm"
			kind="crystal"
			widget
			icon="/app/2fa-icon.svg"
			iconSize={45}
			title="Authentication Required"
			{width}
			hideCloseButton={false}
			componentClass="text-center"
			keepOpen={false}
			validate
			differentiateCloseClick
			on:close
			on:clickclose
			on:submit={handleAuthReturn}
			{...$$restProps}
		>
			{#if message}
				<p>{message}</p>
			{/if}

			{#if data.pass}
				<Input
					type="password"
					required="silent"
					placeholder="Password"
					bind:value={authentication.pass}
					className="w-full! maxW70 mx-auto"
					componentClass=" s__2 w-full! mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.question}
				{#if data.questionList}
					{#each data.questionList as question, index}
						<div class="mb-2">
							<p>{question}</p>
							<Input
								type="text"
								required="silent"
								placeholder="Answer"
								autocomplete="off"
								nativeAutocomplete={false}
								bind:value={answers['q' + (index + 1)]}
								className="w-full! maxW70 mx-auto"
								componentClass=" s__2 w-full! mx-auto text-center border-round mb-2"
							/>
						</div>
					{/each}
					<hr />
				{/if}
			{/if}

			{#if data.pin}
				<Input
					type="pin"
					inputmode="numeric"
					nativeAutocomplete={false}
					required="silent"
					placeholder="PIN Code"
					bind:value={authentication.pin}
					className="w-full! maxW70 mx-auto"
					componentClass=" s__2 w-full! mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.sms}
				<Input
					type="text"
					nativeAutocomplete={false}
					required="silent"
					placeholder="SMS Code"
					bind:value={authentication.sms}
					className="w-full! maxW70 mx-auto"
					componentClass=" s__2 w-full! mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.email}
				<Input
					type="text"
					nativeAutocomplete={false}
					required="silent"
					placeholder="Email Code"
					bind:value={authentication.email}
					className="w-full! maxW70 mx-auto"
					componentClass=" s__2 w-full! mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.twoFA}
				<div class="w-full! maxW70 mx-auto mb-2 flex items-center">
					<div class="w-full! relative">
						<Input
							minLength="6"
							maxLength="6"
							type="search"
							inputmode="numeric"
							preventPattern={Regex.twoFa()}
							rejectPattern={Regex.twoFa()}
							required="silent"
							nativeAutocomplete={false}
							placeholder="2FA Code"
							name="2fa"
							bind:value={authentication.twoFA}
							className="w-full! mx-auto"
							componentClass=" s__2 mx-auto w-full! text-center border-round"
						/>
						<div class="l-r absolute" style="top:5px;">
							<Countdown
								isClock
								restartOnReachEnd
								devideFactor={2}
								pulse={4}
								pause={pauseCountDowns}
								timeBasedClass={{ timeleft: 3, class: 'danger' }}
								tiny
								reverse
								style="width:25px;"
								className="p-2 m-0 text-muted-light"
								on:done={() => (authentication.twoFA = '')}
							/>
						</div>
						{#if browserClipboardReadSupport}
							<div class="l-r absolute" style="top:10px; right:-40px;">
								<Button size="sm" className="" icon="clipboard" kind="white" onClick={autoClipboardFAGrab} data-tip="Paste from clipboard" />
							</div>
						{/if}
					</div>
				</div>
			{/if}

			{#if note}
				<p class="t-6 m-3 text-center">{note}</p>
			{/if}

			{#if ($device.browserSupport.biometrics && !passkeyAvailable) || passkeyAvailable}
				<div class="mt-4 flex flex-col items-center justify-center">
					<div class="mb-1 flex items-center justify-center gap-1">
						<span class="badge badge-bba-primary fs60">NEW</span>
						<span class="fs90 t-6"> Use Passkeys to complete verification</span>
					</div>
					{#if !passkeyAvailable}
						<Link text="Add Passkey Authenticator" icon="arrow-right" iconAlign="right" iconSize={10} className="fs90 t-6" onClick={() => createPasskey()} />
					{:else}
						<Link text="Use Passkey Authenticator" icon="arrow-right" iconAlign="right" iconSize={10} className="fs90 t-6" onClick={() => sendPasskey()} />
					{/if}
				</div>
			{/if}
		</ModalHandler>
	{/if}
{/if}

{#if createPasskeyModal}
	<Modal bind:open={createPasskeyModal} message singleAction actionKind="default round" {width} kind="full">
		<ModularPasskey type="create" />
	</Modal>
{/if}

{#if sendPasskeyModal}
	<Modal bind:open={sendPasskeyModal} message singleAction actionKind="default round" {width} kind="full">
		<ModularPasskey type="get" on:noPasskeys={handleNoPasskeys} on:retry={sendPasskey} />
	</Modal>
{/if}
