<script lang="ts">
	import { onMount } from 'svelte';
	import { Button, ToggleSwitch, ModalHandler } from '$lib/services/elements';
	import { Settings, SettingsInterface } from './services';
	import AuthCheckModal from '../modals/AuthCheck.svelte';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { setAllowNotificationCookie, nativeNotificationTrigger } from '$lib/services/utilities/notifications';
	import { themeData } from '$lib/services/utilities/stores';

	let coreSettings = new Settings();
	let nativeNotifications = true;
	onMount(async () => {
		await coreSettings.getNotifications();
	});

	const handleNativeNotificationsChange = () => {
		if (nativeNotifications) {
			setAllowNotificationCookie(true);
		} else {
			setAllowNotificationCookie(false);
		}
	};
</script>

<p>Below information will be used for security alerts and notifications regarding your account.</p>

<div class="row fs90 mt-3 mb-3 flex gap-2">
	{#if $SettingsInterface.data.notifications}
		<div class="row">
			<div class="t-6 col-5">
				<label for="">Outgoing Payment:</label>
			</div>
			<div class="col-7 flex">
				<div class=" row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyPaymentSMS} size="sm" />
					</div>
				</div>

				<div class=" row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyPaymentEmail} size="sm" />
					</div>
				</div>
			</div>
		</div>

		<div class="row">
			<div class="t-6 col-5">
				<label for="">Outgoing Payment Complete:</label>
			</div>
			<div class="col-7 flex">
				<div class=" row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyPaymentCompleteSMS} size="sm" />
					</div>
				</div>

				<div class=" row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyPaymentCompleteEmail} size="sm" />
					</div>
				</div>
			</div>
		</div>

		<div class="row">
			<div class="t-6 col-5">
				<label for="">Incoming Payment:</label>
			</div>
			<div class="col-7 flex">
				<div class="row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyIncomeSMS} size="sm" />
					</div>
				</div>

				<div class=" row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyIncomeEmail} size="sm" />
					</div>
				</div>
			</div>
		</div>

		<div class="row">
			<div class="t-6 col-5">
				<label for="">New Entity Created (Payee, Wallet, App, etc):</label>
			</div>
			<div class="col-7 flex">
				<div class=" row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyNewPayeeSMS} size="sm" />
					</div>
				</div>

				<div class="row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
						<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.NotifyNewPayeeEmail} size="sm" />
					</div>
				</div>
			</div>
		</div>

		{#if $accountInformation.isMasterUser || $accountInformation.isSuperUser}
			<div class="row">
				<div class="t-6 col-5">
					<label for="">User Sign-in:</label>
				</div>
				<div class="col-7 flex">
					<div class=" row">
						<div class="col-sm-4">SMS</div>
						<div class="col-sm-8">
							<ToggleSwitch bind:checked={$SettingsInterface.data.notifications.SigninAlertSMS} size="sm" />
						</div>
					</div>
				</div>
			</div>
		{/if}

		<div class="row">
			<div class="t-6 col-5">
				<label for="">Native Device Notifications:</label>
			</div>
			<div class="col-7 flex flex-col gap-1">
				<div class="col-7 flex gap-2">
					<ToggleSwitch bind:checked={nativeNotifications} on:change={handleNativeNotificationsChange} size="sm" />
					<Button
						text="Test Send"
						kind="default wire round "
						size="xxxs"
						className="px-2"
						icon="bell-o"
						iconSize={11}
						onClick={() =>
							nativeNotificationTrigger({
								category: 'info',
								kind: 'info',
								id: 1,
								value: 1,
								title: 'Test Notification',
								body: `Test notification from ${$themeData.domain.name}`,
								singleAlert: false
							})}
					/>
				</div>
				<span class="fs80 lh-sm wb-word mt-1">If you don't receive the notification, please check your browser settings.</span>
			</div>
		</div>
	{/if}
</div>
<div>
	<Button text="Save" className="btn-w2" onClick={() => coreSettings.saveNotifications()} />
</div>

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.type}
	<ModalHandler title="Notifications" kind={$SettingsInterface.modal.type} text={$SettingsInterface.modal.text} bind:open={$SettingsInterface.modal.open} on:close={() => coreSettings.modalClose()} />
{/if}

{#if $SettingsInterface.data.authentication && $SettingsInterface.states.authenticate}
	<AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close on:submit={() => coreSettings.saveNotifications()} />
{/if}
