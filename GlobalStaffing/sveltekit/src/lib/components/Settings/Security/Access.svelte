<script lang="ts">
	import { Button, Input, ModalHandler, ToggleSwitch, Link, Ticket, SvgIcon, Context } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { UserSettings, SettingsInterface, AccessInterface } from '../services';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { runA11yKeyup, device } from '$lib/services/utilities/general';
	import { onMount } from 'svelte';
	import { ContentLoader } from '$lib/services/loaders';
	import { FormatString } from '$lib/services/utilities/format';
	import { checkBiometrics, newBiometrics } from '../services';
	import Storage from '$lib/services/utilities/storage';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { setBiometricsCookie } from '$lib/components/Login/services';
	import { RecurringModals } from '../../modals/recurringModals';
	let coreSettings = new UserSettings();

	let storage = new Storage();

	let ui_pinExists = $SettingsInterface.data?.loggedUser?.pinExists;
	let ui_emailCodeExists = $SettingsInterface.data?.loggedUser?.emailSecretCodeExists;
	let ui_twoFAExists = $SettingsInterface.data?.loggedUser?.twoFAExists;
	let isMounted = false;

	onMount(async () => {
		await coreSettings.getCredentials();
		isMounted = true;
	});

	const authSubmit = (name: string) => {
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

	const handleNewBiometric = async () => {
		const bio = await newBiometrics();
		if (bio && bio.status === 'ok') {
			await setBiometricsCookie($accountInformation);
			await coreSettings.getCredentials();
		}
	};

	const recurringModals = new RecurringModals();

	const handleRemoveCredential = async (id: string) => {
		recurringModals.confirmAction({
			title: 'Remove Passkey?',
			text: 'Are you sure you want to remove this passkey?\nOnce removed, it cannot be re-linked to your account. You’ll only be able to create a new passkey.',
			OnSubmitRun: async () => await coreSettings.removeCredential(id)
		});
	};
</script>

{#if isMounted}
	<h5 class="lh-1 mb-2 flex items-center gap-1"><SvgIcon icon="biometric" size={20} /> Passkeys</h5>
	<span class="db mb-4">When available, a passkey can be utilized instead of your two-factor authentication.</span>

	<div class="row">
		<div class="col-12">
			{#if !$AccessInterface.passkey.length}
				<span class="db mb-3">No existing passkeys.</span>
			{:else}
				<div class="w50 mw100 mb-4 flex flex-col gap-2">
					{#each $AccessInterface.passkey as key}
						<Ticket>
							<div class="flex flex-row gap-2">
								<span class="bg-default br-100 flex items-center justify-center" style="width:32px; height:32px;">
									<SvgIcon icon="lock" size={12} className="bba-primary" />
								</span>
								<div class="flex flex-col gap-1">
									<span class="t-6 fs110 lh-1">
										{#if key.name}
											{key.name}
										{:else}
											Unknown Device
										{/if}
									</span>
									<span class="text-muted fs75 lh-1">
										{#if key.lastUsed.toString().startsWith('000')}
											Never used
										{:else}
											Last used on {FormatString.DateWithTime(key.lastUsed)}
										{/if}
									</span>
								</div>
								<span class="ms-auto">
									<Context size="xs" kind="white" items={[{ text: 'Remove', value: 1, onClick: () => handleRemoveCredential(key.id) }]} />
								</span>
							</div>
						</Ticket>
					{/each}
				</div>
			{/if}
		</div>
		<div class="col-12">
			<Button text="Add New Authenticator" size="sm" icon="arrow-right" iconAlign="right" iconSize={12} className="" onClick={handleNewBiometric} />
		</div>
		<!-- <Button text="get test" size="sm" icon="arrow-right" iconAlign="right" iconSize={12} className="" onClick={() => checkBiometrics()} /> -->
	</div>

	<hr class="mt-5" />

	<h5 class="mt-5 mb-4">Extra Security</h5>

	{#if $SettingsInterface.data.loggedUser}
		<div class="db dmaxW60">
			<div class="ns mb-4">
				<div class="flex flex-row items-center gap-2">
					<span class="lh-1 t-6 flex flex-col">
						{_.GetLabel('Two-Factor Authentication')}
						<span class="t-4 fs85 lh-sm">
							{#if ui_twoFAExists}
								Your account is protected by a two-factor authentication.
							{:else}
								It is highly recommended you protect your account with a two-factor authentication.
							{/if}
						</span>
						{#if ui_twoFAExists}
							<span class="bbLink fs90 mt-1" role="button" tabindex="0" on:keyup={(e) => e.key === 'Enter' && handleKeyUp(e)} on:click={() => coreSettings.reset2FA()}> Request Reset </span>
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
			<!-- {#if allowBiometric}
							<div class="mb-4 ns">
								<div class="flex flex-row gap-2 items-center">
									<span class="lh-1 t-6 flex flex-col">
										Biometrics
										<span class="t-4 fs85 lh-sm">Switch from two-factor authentication to biometric verification</span>
									</span>
									<ToggleSwitch className="ms-auto" disabledGrayscale={false} on:check={() => coreSettings.toggleBiometrics()} />
									<Button text="Get Biometric" size="xs" onClick={() => coreSettings.checkBiometrics()} />
								</div>
							</div>
						{/if} -->
			<div class="ns mb-4">
				<div class="flex flex-row items-center gap-2">
					<span class="lh-1 t-6 flex flex-col">
						Pin Code
						<span class="t-4 fs85 lh-sm">
							{#if $SettingsInterface.data.loggedUser.pinExists}
								Your account is protected with PIN code.
							{:else}
								Add a PIN code as an extra security layer of your account.
							{/if}
						</span>
						{#if $SettingsInterface.data.loggedUser.pinExists}
							<span class="bbLink fs90 mt-1" role="button" tabindex="0" on:keyup={(e) => e.key === 'Enter' && handleKeyUp2(e)} on:click={() => coreSettings.changePin(true)}> Change PIN </span>
						{/if}
					</span>
					<ToggleSwitch className="ms-auto" bind:checked={ui_pinExists} on:change={() => coreSettings.changePin(true, true)} />
				</div>
			</div>
			<div class="ns mb-4">
				<div class="flex flex-row items-start gap-2">
					<div class="flex flex-1 flex-col gap-1 pe-4">
						<span class="lh-1 t-6">{_.GetLabel('Email Secret Code')}</span>
						<p class="fs90 db flex-break mb-2">
							Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
						</p>
						<div class="w70 mw100 flex flex-row items-end gap-1">
							<Input type="text" size="sm" disabled={!ui_emailCodeExists} placeholder={ui_emailCodeExists ? '***' : ''} bind:value={$SettingsInterface.data.loggedUser.emailCode} />
							<Button
								disabled={!ui_emailCodeExists}
								text="Change"
								className="btn-w2"
								size="sm"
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

			<div class="ns mb-4">
				<div class="flex flex-row items-center gap-2">
					<span class="lh-1 t-6 flex flex-col">
						Password
						<span class="t-4 fs85 lh-sm"> To change your password, go to <a href="/settings/personal/user" class="t-6">User Settings</a>. </span>
					</span>
				</div>
			</div>

			<div class="ns mb-4">
				<div class="flex flex-row items-center gap-2">
					<span class="lh-1 t-6 flex flex-col">
						Phone Number
						<span class="t-4 fs85 lh-sm"> To change your phone number, go to <a href="/settings/personal/user" class="t-6">User Settings</a>. </span>
					</span>
				</div>
			</div>
		</div>

		<hr class="mt-5 mb-5" />

		<h5 class="mt-0 mb-4">Security Questions</h5>

		<div class="ns w60 mW100 mb-4">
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
		</div>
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
					$SettingsInterface.data.loggedUser.emailCode = '';
				}
			}}
		/>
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
			keepOpen
			on:close={() => {
				coreSettings.closeChangePin();
				ui_pinExists = $SettingsInterface.data.loggedUser.pinExists;
			}}
			on:clickclose={() => {
				coreSettings.closeChangePin();
				ui_pinExists = $SettingsInterface.data.loggedUser.pinExists ? true : false;
				$SettingsInterface.modal.removePin = false;
			}}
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
{:else}
	<ContentLoader />
{/if}
