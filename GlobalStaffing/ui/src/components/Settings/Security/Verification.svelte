<script lang="ts">
	import { Input, Button, SvgIcon, Link, Dropdown, Phone } from '../../../services/elements';
	import { RecurringModals } from '../../modals/recurringModals';
	import _ from '../../../services/utilities/languages';
	import { UserSettings, SettingsInterface } from '../services';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { accountInformation } from '../../../services/utilities/stores';
	import Storage from '../../../services/utilities/storage';

	const coreSettings = new UserSettings();
	const storage = new Storage();
	const _RecurringModals = new RecurringModals();
</script>

<div class="bg-white">
	<div class="col-12 col-md-8">
		<div class="mb-4 mt-4 bg-white shadow-ticket msn p-3 w100">
			<h6>KYC Status</h6>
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
		</div>

		<h5 class="mt-3 mb-1">Verification Information</h5>
		<p class="mb-4">Below information will be used to verify your identity in case you need to regain access to your account.</p>

		{#if $SettingsInterface.data.loggedUser}
			<div class="mb-3">
				<Input type="text" label={_.GetLabel('First Name')} disabled bind:value={$SettingsInterface.data.loggedUser.firstName} />
			</div>
			<div class="mb-3">
				<Input type="text" label={_.GetLabel('Last Name')} disabled bind:value={$SettingsInterface.data.loggedUser.lastName} />
			</div>
			<div class="mb-3 input-group">
				<Input type="email" label={_.GetLabel('Email Address')} bind:value={$SettingsInterface.data.loggedUser.emailAddress} disabled />
				<!-- Nick said there will no need to verify -->
			</div>

			<div class="mb-2 input-group">
				<div class="p-r">
					<Phone
						phoneCode={$SettingsInterface.data.loggedUser.mobileCountryCode}
						phoneNumber={$SettingsInterface.data.loggedUser.mobile}
						label={_.GetLabel('Mobile Phone')}
						required
						disabled
					/>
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

			<div class="mb-3">
				<Input type="text" label={_.GetLabel('Email Secret Code')} bind:value={$SettingsInterface.data.loggedUser.emailCode} />
			</div>
			<p class="fs11 db mb-4">
				Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
			</p>

			<Button text={_.GetLabel('Save')} className="px-5 mt-3" onClick={() => coreSettings.saveEmailSecret()} />
		{/if}
	</div>
</div>

<!-- this is auth check modal, which will handle all types of required auth check -->
{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
	{#if $SettingsInterface.modal.name == 'Verification'}
		<AuthCheckModal
			bind:open={$SettingsInterface.states.authenticate}
			bind:data={$SettingsInterface.data.authentication}
			on:close={() => coreSettings.modalClose(true)}
			on:submit={() => coreSettings.saveEmailSecret()}
		/>
	{:else}
		<AuthCheckModal
			bind:open={$SettingsInterface.states.authenticate}
			bind:data={$SettingsInterface.data.authentication}
			on:close={() => coreSettings.modalClose(true)}
			on:submit={() => coreSettings.resetQuestions()}
		/>
	{/if}
{/if}

<style>
	.fs11 {
		font-size: 11px;
	}
</style>
