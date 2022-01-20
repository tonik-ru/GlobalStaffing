<script lang="ts">
  import {Input, Label, ToggleSwitch, Dropdown} from '../../../services/elements';
  export let formData;
  export let expires;

</script>

<div class="row mb-3">
  <div class="col-4 mt-2">
    <Label text="Email Address:" className="align-middle"/>
  </div>
  <div class="col-8">
    <Input type="email"  bind:value={formData.emailAddress} disabled={formData.id ? true : false} />
  </div>
</div>

<div class="row mb-3">
  <div class="col-4 mt-2">
    <Label text="First Name:" className="align-middle"/>
  </div>
  <div class="col-8">
    <Input type="text" bind:value={formData.firstName} disabled={formData.id ? true : false}/>
  </div>
</div>

<div class="row mb-3">
  <div class="col-4 mt-2">
    <Label text="Last Name:" className="align-middle"/>
  </div>
  <div class="col-8">
    <Input type="text" bind:value={formData.lastName} disabled={formData.id ? true : false} />
  </div>
</div>

<div class="row mb-2">
  <div class="col-4 mt-3">
    <Label text="Invite Expires After:" className="align-middle"/>
  </div>
  <div class="col-8">
    <Dropdown items={expires} disabled={formData.id ? true : false} bind:selectedValue={formData.inviteExpireMin}/>
  </div>
</div>  
<hr>

<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Transfers:" className="align-middle" />
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowTransfer}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Profiles:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowProfiles}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Recipients:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowRecipient}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Transactions:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowInvoices}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Users:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowUser}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Deposits:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowDepositSchedule}/>
  </div>
</div> 
<div class="row mb-4">
  <div class="col-4">
    <Label text="Allow Internal:" className="align-middle"/>
  </div>
  <div class="col-8">
    <ToggleSwitch bind:value={formData.allowInternalInvoices}/>
  </div>
</div> 