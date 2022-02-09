<script lang="ts">
import { onMount } from 'svelte';
import {Button, ToggleSwitch, ModalHandler} from '../../services/elements';
import {Settings, SettingsInterface} from './services';
import AuthCheckModal from '../modals/AuthCheck.svelte';

let coreSettings = new Settings;

let notifyObj = {
  ConfirmOutgoing: null,
  NotifyPaymentSMS: null,
  NotifyPaymentEmail: null,
  NotifyPaymentCompleteSMS: null,
  NotifyPaymentCompleteEmail: null,
  NotifyIncomeSMS: null,
  NotifyIncomeEmail: null,
  NotifyNewPayeeSMS: null,
  NotifyNewPayeeEmail: null,
  SigninAlertSMS: null
};

const saveNotifications = async () => {
    let res = await coreSettings.saveNotifications(notifyObj);
	handleAuthCheck(res);
}

onMount(async() => {
  await coreSettings.getNotifications();
  notifyObj = $SettingsInterface.data.notifications;
})

const handleAuthCheck = async (res) => {
	var hasAuthCheck = Object.keys(res.authentication).some(k => res.authentication[k]);
	console.log(hasAuthCheck)
	if(hasAuthCheck){
	  authObject = res.authentication;
	  // openModal = true;
	  needAuthCheck = true;
	  return;
	}
	// here it should handle success modal too
  }
  let needAuthCheck = false;
  let authObject;
  let authCheck;

</script>

<div class="bg-white p30 shadow-ticket">
  <h4 class="pb30">Notifications</h4>
  <div>
    <p>Below information will be used for security alerts and notifications regarding your account.</p>
    <hr>
    <div class="row mb-3">

      <div class="row py-2">
        <div class="col-4">
          <label for="">Outgoing Payment:</label>
        </div>
        <div class="col-8 d-flex">
          <div class="mb-3 row">
            <div class="col-sm-4 text-secondary">SMS</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={notifyObj.NotifyPaymentSMS}/>            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4 text-secondary">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={notifyObj.NotifyPaymentEmail} />            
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
              <ToggleSwitch bind:value={notifyObj.NotifyPaymentCompleteSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={notifyObj.NotifyPaymentCompleteEmail} />            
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
              <ToggleSwitch bind:value={notifyObj.NotifyIncomeSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={notifyObj.NotifyIncomeEmail} />            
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
              <ToggleSwitch bind:value={notifyObj.NotifyNewPayeeSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={notifyObj.NotifyNewPayeeEmail} />            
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
              <ToggleSwitch bind:value={notifyObj.SigninAlertSMS} />            
            </div>
          </div>

        </div>
      </div>

    </div>
    <hr>
    <Button text='Save' className="px-4" onClick={saveNotifications} />
  </div>
  
</div>

{#if $SettingsInterface.objects.modalType && $SettingsInterface.objects.openModal }
<ModalHandler title="Notifications" kind={$SettingsInterface.objects.modalType} text={$SettingsInterface.objects.modalMessage} bind:open={$SettingsInterface.objects.openModal}>

</ModalHandler>
{/if}

{#if needAuthCheck}
<AuthCheckModal bind:authCheck bind:needToCheck={authObject} on:close={() => needAuthCheck = false} bind:openModal={needAuthCheck} on:submit={()=> submitAuthCheck() } />

{/if}
