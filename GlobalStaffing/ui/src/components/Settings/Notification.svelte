<script lang="ts">
import { onMount } from 'svelte';
import {Button, ToggleSwitch, ModalHandler} from '../../services/elements';
import {Settings, SettingsInterface} from './services';
import AuthCheckModal from '../modals/AuthCheck.svelte';

let coreSettings = new Settings;

// let notifyObj:any = {
//   ConfirmOutgoing: null,
//   NotifyPaymentSMS: null,
//   NotifyPaymentEmail: null,
//   NotifyPaymentCompleteSMS: null,
//   NotifyPaymentCompleteEmail: null,
//   NotifyIncomeSMS: null,
//   NotifyIncomeEmail: null,
//   NotifyNewPayeeSMS: null,
//   NotifyNewPayeeEmail: null,
//   SigninAlertSMS: null
// };

// const saveNotifications = async () => {
//     await coreSettings.saveNotifications();
// 	// handleAuthCheck(res);
// }

onMount(async() => {
  await coreSettings.getNotifications();
})

// const handleAuthCheck = async (res) => {
// 	var hasAuthCheck = Object.keys(res.authentication).some(k => res.authentication[k]);
// 	console.log(hasAuthCheck)
// 	if(hasAuthCheck){
// 	  authObject = res.authentication;
// 	  // openModal = true;
// 	  needAuthCheck = true;
// 	  return;
// 	}
// 	// here it should handle success modal too
//   }
  let needAuthCheck = false;
  let authObject;

const submitAuthCheck = async () => {
    alert("aASDAS")
}

</script>

<div class="bg-white p30 shadow-ticket">
  <h4 class="pb30">Notifications</h4>
  <div>
    <p>Below information will be used for security alerts and notifications regarding your account.</p>
    <hr>
    <div class="row mb-3">
		{#if $SettingsInterface.data.notifications}
			<div class="row py-2">
				<div class="col-4">
				<label for="">Outgoing Payment:</label>
				</div>
				<div class="col-8 d-flex">
				<div class="mb-3 row">
					<div class="col-sm-4 text-secondary">SMS</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyPaymentSMS}/>            
					</div>
				</div>

				<div class="mb-3 row">
					<div class="col-sm-4 text-secondary">Email</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyPaymentEmail} />            
					</div>
				</div>

				</div>
			</div>

			<div class="row py-2">
				<div class="col-4">
				<label for="">Outgoing Payment Complete:</label>
				</div>
				<div class="col-8 d-flex">
				<div class="mb-3 row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyPaymentCompleteSMS} />            
					</div>
				</div>

				<div class="mb-3 row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyPaymentCompleteEmail} />            
					</div>
				</div>

				</div>
			</div>

			<div class="row py-2">
				<div class="col-4">
				<label for="">Incoming Payment:</label>
				</div>
				<div class="col-8 d-flex">
				<div class="mb-3 row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyIncomeSMS} />            
					</div>
				</div>

				<div class="mb-3 row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyIncomeEmail} />            
					</div>
				</div>

				</div>
			</div>

			<div class="row py-2">
				<div class="col-4">
				<label for="">New Entity Created (Payee, Wallet, App, etc):</label>
				</div>
				<div class="col-8 d-flex">
				<div class="mb-3 row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyNewPayeeSMS} />            
					</div>
				</div>

				<div class="mb-3 row">
					<div class="col-sm-4">Email</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.NotifyNewPayeeEmail} />            
					</div>
				</div>

				</div>
			</div>

			<div class="row py-2">
				<div class="col-4">
				<label for="">User Sign-in:</label>
				</div>
				<div class="col-8 d-flex">
				<div class="mb-3 row">
					<div class="col-sm-4">SMS</div>
					<div class="col-sm-8">
					<ToggleSwitch bind:value={$SettingsInterface.data.notifications.SigninAlertSMS} />            
					</div>
				</div>

				</div>
			</div>
		{/if}
    </div>
    <hr>
    <Button text='Save' className="px-4" onClick={() => coreSettings.saveNotifications()} />
  </div>
  
</div>

{#if $SettingsInterface.modal.open && $SettingsInterface.modal.type }
	<ModalHandler title="Notifications" kind={$SettingsInterface.modal.type} text={$SettingsInterface.modal.text} bind:open={$SettingsInterface.modal.open} on:close={() => coreSettings.modalClose() } />
{/if}

{#if $SettingsInterface.data.authentication && $SettingsInterface.states.authenticate }
	<AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close on:submit={()=> coreSettings.saveNotifications() } />

{/if}
