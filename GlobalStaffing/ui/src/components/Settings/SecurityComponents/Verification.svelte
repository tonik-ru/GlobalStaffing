<script lang="ts">

  import {Input, Button, SvgIcon, Link, Dropdown, Phone} from "../../../services/elements";
  import _ from '../../../services/utilities/languages';
  import {UserSettings, SettingsInterface} from "../services";
  import AuthCheckModal from '../../modals/AuthCheck.svelte';

  const coreSettings = new UserSettings;

</script>
  
<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Verification')}</h5>
  <p>Below information will be used to verify your identity in case you need to regain access to your account.</p>
  
  <div class="col-6 col-sm-12">
    {#if $SettingsInterface.data.loggedUser}
      <div class="mb-3">
        <Input type="text" label={_.GetLabel("First Name")} disabled={$SettingsInterface.data.loggedUser.firstName} bind:value={$SettingsInterface.data.loggedUser.firstName} />
      </div>
      <div class="mb-3">
        <Input type="text" label={_.GetLabel("Last Name")} disabled={$SettingsInterface.data.loggedUser.lastName} bind:value={$SettingsInterface.data.loggedUser.lastName} />
      </div>
      <div class="mb-3 input-group">
        <Input type="email" label={_.GetLabel("Email Address")} bind:value={$SettingsInterface.data.loggedUser.emailAddress} disabled />
        <!-- Nick said there will no need to verify -->
        <!-- <div class="mt-4">
          <div class="verify_check">
            <SvgIcon icon="warning-red" />
            <span class="ms-2">{_.GetLabel("NOT VERIFIED")}</span>
          </div>
          <Button kind="default" text={_.GetLabel('verify')}/>

        </div> -->
      </div>

      <div class="mb-3 input-group">
        <div class='p-r'>
          <Phone bind:phoneCode={$SettingsInterface.data.loggedUser.mobileCountryCode} bind:phoneNumber={$SettingsInterface.data.loggedUser.mobile} label={_.GetLabel("Mobile Phone")} required disabled />
          <!-- <Dropdown flags search size="sm" className='p-a w30' items={countries} itemsConstructor="text:name,value:code"  />
          <Label text='1+' className='p-a top-50 start-50'/>
          <Input type="text" componentClass="ht75 pl50" /> -->
        </div>
        
        <!-- <div class="mt-4">
          <div class="verify_check">
            <SvgIcon icon="warning-red" />
            <span class="ms-2">NOT VERIFIED</span>
          </div>
          <Button kind="default" text={_.GetLabel('verify')}/>

        </div> -->
      </div>

      <div class="mb-3">
        <Input type="text" label="Secret Question 1:" disabled={true} placeholder="hidden"/>
      </div>

      <div class="mb-3">
        <Input type="text" label="Secret Question 2:" disabled={true} placeholder="hidden"/>
      </div>
      <div class="mb-3">
        <Input type="text" label="Secret Question 3:" disabled={true} placeholder="hidden"/>
      </div>
      <div class="mb-3">
        <Link text={_.GetLabel("Reset Secret Questions")} icon="refresh" iconSize="xxxs" onClick={() => coreSettings.resetQuestions() } />
      </div>
      

      <div class="mb-3">
        <Input type="text" label={_.GetLabel("Email Secret Code")} bind:value={$SettingsInterface.data.loggedUser.emailCode} />
      </div>
      <p class="fs11">
        Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
      </p>
	  <!-- TODO: Save api call -->
      <Button text={_.GetLabel('Save')} className="px-5 mt-3" onClick={() => coreSettings.saveEmailSecret()} />
	  {/if}
    </div>
</div>

  <!-- this is auth check modal, which will handle all types of required auth check -->
{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication }
	{#if $SettingsInterface.modal.name == 'Verification'}
		<AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close={() => coreSettings.modalClose(true) } on:submit={()=> coreSettings.saveEmailSecret() } />
	{:else}
		<AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close={() => coreSettings.modalClose(true) } on:submit={()=> coreSettings.resetQuestions() } />
	{/if}

{/if}

<style>
  .fs11{
    font-size: 11px;
  }
</style>
  