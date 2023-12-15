<script lang="ts">
	import { Input, Button, SvgIcon, Link, Dropdown, Phone, Modal, Label } from '$lib/services/elements';
	import { RecurringModals } from '../../modals/recurringModals';
	import _ from '$lib/services/utilities/languages';
	import { UserSettings, SettingsInterface, prepareAccountDelete, AccountControlInterface, removeAccount } from '../services';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { runA11yKeyup, device } from '$lib/services/utilities/general';
	import Storage from '$lib/services/utilities/storage';
	import { permissions } from '$lib/services/utilities/permissions';
	import ModalHandler from '../../modals/ModalHandler.svelte';
	import ToggleSwitch from '../../elements/ToggleSwitch.svelte';
	import { onMount } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';

	const coreSettings = new UserSettings();
	const storage = new Storage();
	const _RecurringModals = new RecurringModals();

	let isMounted = false;
	let allowBiometric = false;
	onMount(async () => {
		isMounted = true;

		if (window.PublicKeyCredential) {
			allowBiometric = true;
		}
	});

	// let ui_resetPassword = false;
	// let ui_resetPIN = false;
	let ui_pinExists = $SettingsInterface.data?.loggedUser?.pinExists;
	let ui_emailCodeExists = $SettingsInterface.data?.loggedUser?.emailSecretCodeExists;
	let ui_twoFAExists = $SettingsInterface.data?.loggedUser?.twoFAExists;

	const authSubmit = (name: string) => {
		// debugger;
		if (name === 'saveEmailSecret') {
			coreSettings.saveEmailSecret();
		} else if (name === 'changePassword') {
			coreSettings.changePassword();
		} else if (name === 'changePin') {
			coreSettings.changePin();
		} else if (name === 'Reset2FA') {
			coreSettings.reset2FA();
		} else if (name === 'resetQuestions') {
			coreSettings.resetQuestions();
		}
	};

	const handleKeyUp = (e: any) => {
		runA11yKeyup(e, coreSettings.reset2FA);
	};

	const handleKeyUp2 = (e: any) => {
		runA11yKeyup(e, coreSettings.changePin, true);
	};

	// const biometric_create = async () => {

	// 	const credential = await navigator.credentials.create({
	// 	publicKey: publicKeyCredentialCreationOptions
	// });
	// }
</script>

{#if isMounted}
	<div class="bg-white">
		<div class="col-12 col-md-8">
			<h5 class="mt-4 mb-2">KYC Status</h5>
			{#if $accountInformation.kycApproved}
				<span class="d-flex flex-row gap-2"><SvgIcon icon="check-circle-green" /> Your KYC is approved.</span>
			{:else if ($accountInformation.kycSubmitted && !$accountInformation.kycApproved) || (storage.getCookie('kycSubmitted') && !$accountInformation.kycApproved)}
				<span class="d-flex flex-row gap-2">
					<SvgIcon icon="/nopack/animated-fixed-loader" /> Your KYC verification is pending. Please check again in a few minutes or contact our support.
				</span>
			{:else}
				<span class="d-flex flex-row gap-2"><SvgIcon icon="warning-red" /> Your KYC is not yet submitted! Please submit it as soon as possible.</span>
				<Button kind="default mt-3" text="Submit KYC" onClick={() => location.replace('/login?getKYC')} />
			{/if}

			<h5 class="mt-5 mb-4">User Information</h5>

			{#if $SettingsInterface.data.loggedUser}
				<div class="mb-3">
					<Input type="text" label={_.GetLabel('First Name')} disabled bind:value={$SettingsInterface.data.loggedUser.firstName} />
				</div>
				<div class="mb-3">
					<Input type="text" label={_.GetLabel('Last Name')} disabled bind:value={$SettingsInterface.data.loggedUser.lastName} />
				</div>
				<div class="mb-3">
					<Input type="email" label={_.GetLabel('Email Address')} bind:value={$SettingsInterface.data.loggedUser.emailAddress} disabled />
				</div>

				<div class="mb-2">
					<Input type="password" label={_.GetLabel('Password')} value="*****" disabled />
				</div>
				<div class="mb-3">
					<Link text="Reset Password" icon="refresh" iconSize="xxxs" onClick={() => coreSettings.changePassword(true)} />
				</div>

				<div class="mb-2 input-group">
					<div class="p-r">
						<Phone phoneCode={$SettingsInterface.data.loggedUser.mobileCountryCode} phoneNumber={$SettingsInterface.data.loggedUser.mobile} label={_.GetLabel('Mobile Phone')} required disabled />
					</div>
				</div>
				<div class="mb-3">
					<Link text="Reset Phone Number" icon="refresh" iconSize="xxxs" onClick={() => _RecurringModals.featureNotAvailable()} />
				</div>

				<div class="mb-3">
					<Input type="text" label="Secret Question 1:" disabled={true} placeholder="hidden" />
				</div>

				<div class="mb-3">
					<Input type="text" label="Secret Question 2:" disabled={true} placeholder="hidden" />
				</div>
				<div class="mb-2">
					<Input type="text" label="Secret Question 3:" disabled={true} placeholder="hidden" />
				</div>
				<div class="mb-3">
					<Link text={_.GetLabel('Reset Secret Questions')} icon="refresh" iconSize="xxxs" onClick={() => coreSettings.resetQuestions()} />
				</div>

				<h5 class="mt-5 mb-4">Extra Security</h5>

				{#if $SettingsInterface.data.loggedUser}
					<div class="mb-4 ns">
						<div class="d-flex flex-row gap-2 ai-c">
							<span class="lh-1 t-6 d-flex flex-column">
								{_.GetLabel('Two-Factor Authentication')}
								<span class="t-4 fs85 lh-sm">
									{#if ui_twoFAExists}
										Your account is protected by a two-factor authentication.
									{:else}
										It is highly recommended you protect your account with a two-factor authentication.
									{/if}
								</span>
								{#if ui_twoFAExists}
									<span class="bbLink fs90 mt-1" role="button" tabindex="0" on:keyup={handleKeyUp} on:click={() => coreSettings.reset2FA()}> Request Reset </span>
								{/if}
							</span>
							<ToggleSwitch
								className="ms-auto"
								disabled={ui_twoFAExists}
								data-tip={ui_twoFAExists ? "Two-Factor Authentication can't be disabled" : undefined}
								disabledGrayscale={false}
								bind:checked={ui_twoFAExists}
								on:check={() => coreSettings.reset2FA()}
							/>
						</div>
					</div>
					{#if allowBiometric}
						<div class="mb-4 ns">
							<div class="d-flex flex-row gap-2 ai-c">
								<span class="lh-1 t-6 d-flex flex-column">
									Biometrics
									<span class="t-4 fs85 lh-sm">Switch from two-factor authentication to biometric verification</span>
								</span>
								<ToggleSwitch className="ms-auto" disabledGrayscale={false} on:check={() => coreSettings.toggleBiometrics()} />
								<Button text="Get Biometric" size="xs" onClick={() => coreSettings.checkBiometrics()} />
							</div>
						</div>
					{/if}
					<div class="mb-4 ns">
						<div class="d-flex flex-row gap-2 ai-c">
							<span class="lh-1 t-6 d-flex flex-column">
								Pin Code
								<span class="t-4 fs85 lh-sm">
									{#if $SettingsInterface.data.loggedUser.pinExists}
										Your account is protected with PIN code.
									{:else}
										Add a PIN code as an extra security layer of your account.
									{/if}
								</span>
								{#if $SettingsInterface.data.loggedUser.pinExists}
									<span class="bbLink fs90 mt-1" role="button" tabindex="0" on:keyup={handleKeyUp2} on:click={() => coreSettings.changePin(true)}> Change PIN </span>
								{/if}
							</span>
							<ToggleSwitch className="ms-auto" bind:checked={ui_pinExists} on:change={() => coreSettings.changePin(true, true)} />
						</div>
					</div>
					<div class="mb-4 ns">
						<div class="d-flex flex-row gap-2 ai-s">
							<div class="flex-1 d-flex flex-column gap-1 pe-4">
								<span class="lh-1 t-6">{_.GetLabel('Email Secret Code')}</span>
								<p class="fs11 db mb-2 flex-break">
									Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
								</p>
								<div class="d-flex flex-row ai-e gap-1 w70 mw100">
									<Input type="text" size="sm m-md" disabled={!ui_emailCodeExists} placeholder={ui_emailCodeExists ? '***' : ''} bind:value={$SettingsInterface.data.loggedUser.emailCode} />
									<Button
										disabled={!ui_emailCodeExists}
										text="Change"
										className="btn-w2"
										size="sm m-md"
										onClick={() => {
											coreSettings.saveEmailSecret();
											ui_emailCodeExists = $SettingsInterface.data.loggedUser.emailSecretCodeExists ? true : false;
										}}
									/>
								</div>
							</div>
							<ToggleSwitch className="ms-auto mt-3" bind:checked={ui_emailCodeExists} on:uncheck={() => $SettingsInterface.data.loggedUser.emailSecretCodeExists && coreSettings.saveEmailSecret()} />
						</div>
					</div>
				{/if}

				{#if $permissions.isSuperUser || $permissions.isMasterUser}
					<h5 class="mt-5 mb-4">Account Control</h5>
					<Link text="Delete Account" className="link-danger" onClick={() => prepareAccountDelete()} />
				{/if}
			{/if}
		</div>
	</div>
{/if}

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name === 'changePassword'}
	<ModalHandler title="Change Password" validate widget singleAction={false} bind:open={$SettingsInterface.modal.open} on:submit={() => coreSettings.changePassword()}>
		<div class="mb-3">
			<Input type="password" label={_.GetLabel('Old Password')} bind:value={$SettingsInterface.data.passwordObj.passwordOld} required="ignorePattern" />
		</div>
		<div class="mb-3">
			<Input type="password" label={_.GetLabel('New Password')} bind:value={$SettingsInterface.data.passwordObj.passwordNew} required />
		</div>
		<div class="mb-3">
			<Input type="password-confirm" label={_.GetLabel('pConfirmPass')} bind:value={$SettingsInterface.data.passwordObj.confirmPassword} required />
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.name === 'changePin'}
	<ModalHandler
		title="Change PIN"
		validate
		widget
		singleAction={false}
		bind:open={$SettingsInterface.modal.open}
		on:submit={() => coreSettings.changePin()}
		differentiateCloseClick
		on:close={() => (ui_pinExists = $SettingsInterface.data.loggedUser.pinExists)}
		on:clickclose={() => ((ui_pinExists = $SettingsInterface.data.loggedUser.pinExists ? true : false), ($SettingsInterface.modal.removePin = false))}
	>
		{#if $SettingsInterface.data.loggedUser && $SettingsInterface.data.loggedUser.pinExists}
			<div class="mb-3">
				<Input validate-type="pin" type="pin" label={_.GetLabel('Old PIN')} bind:value={$SettingsInterface.data.pinObj.pinOld} required />
			</div>
		{/if}
		{#if !$SettingsInterface.modal.removePin}
			<div class="mb-3">
				<Input validate-type="pin" type="pin" label={_.GetLabel('New PIN')} bind:value={$SettingsInterface.data.pinObj.pinNew} required />
			</div>
			<div class="mb-3">
				<Input validate-type="pin" type="pin" label={_.GetLabel('Confirm PIN')} bind:value={$SettingsInterface.data.pinObj.pinConfirm} required />
			</div>
		{/if}
		<!-- <Button text={_.GetLabel('Create PIN')} className="px-5 mt-3" validate="createPIN" onClick={() => coerSettings.changePin()} /> -->
	</ModalHandler>
{/if}

<!-- this is auth check modal, which will handle all types of required auth check -->
{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
	<AuthCheckModal
		bind:data={$SettingsInterface.data.authentication}
		bind:open={$SettingsInterface.states.authenticate}
		on:close={() => coreSettings.modalClose(true)}
		on:submit={() => authSubmit($SettingsInterface.modal.name)}
		differentiateCloseClick
		on:clickclose={() => {
			coreSettings.modalClose(true);
			if ($SettingsInterface.modal.name == 'Reset2FA') {
				ui_twoFAExists = $SettingsInterface.data.loggedUser?.twoFAExists;
			}
			if ($SettingsInterface.modal.name == 'saveEmailSecret') {
				ui_emailCodeExists = $SettingsInterface.data?.loggedUser?.emailSecretCodeExists;
				$SettingsInterface.data.loggedUser.emailCode = null;
			}
		}}
	/>
{/if}

{#if $AccountControlInterface.accountDelete.open}
	<Modal title="Account Delete" validate kind="crystal" actionText="Remove Account" bind:open={$AccountControlInterface.accountDelete.open} on:submit={() => removeAccount(false)}>
		<div class="mb-4">
			<Input label="Reason for deleting" bind:value={$AccountControlInterface.accountDelete.reason} />
		</div>
		<h6 class="mb-1">Balances per coin in your account</h6>
		<p class="fs90">Enter a wallet address for each of your coin, to which we should withdraw your funds.</p>
		{#each $AccountControlInterface.accountDelete.balanceGroups as balance}
			<div class="mb-3">
				<Label
					text="Coin: {balance.coinCode} ({balance.network} Network)*"
					subText="Balance: {FormatString.Currency(balance.coinBalance, { currency: balance.coinCode, forceCrypto: true })} ({FormatString.Currency(balance.fiatBalance)})"
				/>
				<div class="d-flex flex-column gap-1">
					<Input placeholder="{balance.coinCode} Wallet Address..." required bind:value={balance.withdrawAddress} />
					<p class="fs85 t-6">To avoid potential loss of funds, please ensure that your {balance.coinCode} address is on the {balance.network} network!</p>
				</div>
			</div>
		{/each}
	</Modal>
{/if}

<style>
	.fs11 {
		font-size: 11px;
	}
</style>
