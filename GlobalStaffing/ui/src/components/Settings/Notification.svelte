<script lang="ts">
import ToggleSwitch from "../elements/ToggleSwitch.svelte";
import {Button} from '../../services/elements';


let chkNotifyPaymentSMS = null;
let chkNotifyPaymentEmail = null;

let chkNotifyPaymentCompleteSMS = null;
let chkNotifyPaymentCompleteEmail = null;

let chkNotifyIncomeSMS = null;
let chkNotifyIncomeEmail = null;

let chkNotifyNewPayeeSMS = null;
let chkNotifyNewPayeeEmail = null;

const saveNotifications = () => {
  let notifyObj = {
    chkNotifyPaymentSMS,
    chkNotifyPaymentEmail,
    chkNotifyPaymentCompleteSMS,
    chkNotifyPaymentCompleteEmail,
    chkNotifyIncomeSMS,
    chkNotifyIncomeEmail,
    chkNotifyNewPayeeSMS,
    chkNotifyNewPayeeEmail
  }
  console.log(notifyObj);
  // will call save api here
}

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
            <div class="col-sm-4 text-secondary fw-bold">SMS</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={chkNotifyPaymentSMS}/>            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4 text-secondary fw-bold">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={chkNotifyPaymentEmail} />            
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
              <ToggleSwitch bind:value={chkNotifyPaymentCompleteSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={chkNotifyPaymentCompleteEmail} />            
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
              <ToggleSwitch bind:value={chkNotifyIncomeSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={chkNotifyIncomeEmail} />            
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
              <ToggleSwitch bind:value={chkNotifyNewPayeeSMS} />            
            </div>
          </div>

          <div class="mb-3 row">
            <div class="col-sm-4">Email</div>
            <div class="col-sm-8">
              <ToggleSwitch bind:value={chkNotifyNewPayeeEmail} />            
            </div>
          </div>

        </div>
      </div>

    </div>
    <hr>
    <Button text='Save' className="px-4" onClick={saveNotifications} />
  </div>
  
</div>