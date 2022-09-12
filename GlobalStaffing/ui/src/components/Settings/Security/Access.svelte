<script>
	import { Button, Input, ModalHandler } from '../../../services/elements';
	import _ from '../../../services/utilities/languages';
	import { UserSettings, SettingsInterface } from '../services';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { activeRoute } from '@roxi/routify';
	import { onMount } from 'svelte';

	onMount(() => {
		console.log($activeRoute);
		debugger;
	});

	let coerSettings = new UserSettings();
</script>

<div class="bg-white col-6 col-sm-12-mob">
	<div id="changePassword">
		<h5 class="my-4">{_.GetLabel('Password')}</h5>
		<div class="mb-3">
			<Input type="password" label={_.GetLabel('Old Password')} bind:value={$SettingsInterface.data.passwordObj.passwordOld} required="ignorePattern" />
		</div>
		<div class="mb-3">
			<Input type="password" label={_.GetLabel('New Password')} bind:value={$SettingsInterface.data.passwordObj.passwordNew} required />
		</div>
		<div class="mb-3">
			<Input type="password-confirm" label={_.GetLabel('pConfirmPass')} bind:value={$SettingsInterface.data.passwordObj.confirmPassword} required />
		</div>
		<Button
			text={_.GetLabel('Change Password')}
			className="px-5 mt-3"
			validate="changePassword"
			onClick={() => {
				($SettingsInterface.modal.name = 'changePassword'), coerSettings.changePassword();
			}} />
		<!-- Setting modal name for again call from Auth modal -->
	</div>

	<hr />
	<div id="createPIN">
		<h5 class="my-4">{_.GetLabel('PIN code')}</h5>
		{#if $SettingsInterface.data.loggedUser && $SettingsInterface.data.loggedUser.pinExists}
			<div class="mb-3">
				<Input validate-type="pin" type="pin" label={_.GetLabel('Old PIN')} bind:value={$SettingsInterface.data.pinObj.pinOld} required />
			</div>
		{/if}
		<div class="mb-3">
			<Input validate-type="pin" type="pin" label={_.GetLabel('New PIN')} bind:value={$SettingsInterface.data.pinObj.pinNew} required />
		</div>
		<div class="mb-3">
			<Input validate-type="pin" type="pin" label={_.GetLabel('Confirm PIN')} bind:value={$SettingsInterface.data.pinObj.pinConfirm} required />
		</div>
		<Button text={_.GetLabel('Create PIN')} className="px-5 mt-3" validate="createPIN" onClick={() => coerSettings.changePin()} />
	</div>
	<hr />
	<h5 class="my-4">{_.GetLabel('Two-Factor Authentication')}</h5>
	<p>Once reset, you will be prompted to relogin.</p>
	<Button text={_.GetLabel('Reset Code')} className="px-5 mt-3" onClick={() => coerSettings.reset2FA()} />
</div>

{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
	<AuthCheckModal
		bind:data={$SettingsInterface.data.authentication}
		bind:open={$SettingsInterface.states.authenticate}
		on:close={() => coerSettings.modalClose(true)}
		on:submit={() => ($SettingsInterface.modal.name == 'changePassword' ? coerSettings.changePassword() : undefined)}
		on:submit={() => ($SettingsInterface.modal.name == 'changePin' ? coerSettings.changePin() : undefined)}
		on:submit={() => ($SettingsInterface.modal.name == 'Reset2FA' ? coerSettings.reset2FA() : undefined)}
		note={$SettingsInterface.modal.name === 'Reset2FA' ? 'After confirmation, relogin will be promted!' : ''} />
{/if}

{#if $SettingsInterface.states.saveSuccess}
	<ModalHandler title="Success" type="success" bind:open={$SettingsInterface.states.saveSuccess} />
{/if}

{#if $SettingsInterface.modal.error && $SettingsInterface.modal.open && $SettingsInterface.modal.type == 'error'}
	<ModalHandler text={$SettingsInterface.modal.text} type="error" bind:open={$SettingsInterface.modal.error} />
{/if}
