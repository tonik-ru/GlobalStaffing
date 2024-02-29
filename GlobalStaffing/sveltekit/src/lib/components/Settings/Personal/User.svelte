<script lang="ts">
	import { Input, Button, SvgIcon, Link, Dropdown, Phone, Modal, Label } from '$lib/services/elements';
	import { RecurringModals } from '../../modals/recurringModals';
	import _ from '$lib/services/utilities/languages';
	import { UserSettings, SettingsInterface, prepareAccountDelete, AccountControlInterface, removeAccount } from '../services';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { accountInformation } from '$lib/services/utilities/stores';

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

	// const biometric_create = async () => {

	// 	const credential = await navigator.credentials.create({
	// 	publicKey: publicKeyCredentialCreationOptions
	// });
	// }
</script>

{#if isMounted}
	<h5 class="">KYC Status</h5>
	{#if $accountInformation.kycApproved}
		<span class="d-flex flex-row gap-2"><SvgIcon icon="check-circle-green" /> Your KYC is approved.</span>
	{:else if ($accountInformation.kycSubmitted && !$accountInformation.kycApproved) || (storage.getCookie('kycSubmitted') && !$accountInformation.kycApproved)}
		<span class="d-flex flex-row gap-2">
			<SvgIcon icon="/nopack/animated-fixed-loader" /> Your KYC verification is pending. Please check again in a few minutes or contact our support.
		</span>
	{:else}
		<span class="d-flex flex-row gap-2"><SvgIcon icon="warning-red" /> Your KYC is not yet submitted! Please submit it as soon as possible.</span>
		<Button kind="primary mt-3" size="sm" icon="arrow-right" iconAlign="right" iconSize={12} className="btn-w1" text="Submit KYC" onClick={() => location.replace('/login?getKYC')} />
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

		{#if $permissions.isSuperUser || $permissions.isMasterUser}
			<h5 class="mt-5 mb-4">Account Control</h5>
			<Link text="Delete Account" className="link-danger" onClick={() => prepareAccountDelete()} />
		{/if}
	{/if}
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
		}}
	/>
{/if}

<style>
	.fs11 {
		font-size: 11px;
	}
</style>
