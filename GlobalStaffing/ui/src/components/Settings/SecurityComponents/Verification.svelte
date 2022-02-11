<script lang="ts">

  import {Input, Button, SvgIcon, Link, Dropdown, Phone} from "../../../services/elements";
  import _ from '../../../services/utilities/languages';
  import {UserSettings, SettingsInterface} from "../services";
  import AuthCheckModal from '../../modals/AuthCheck.svelte';

  const coreSettings = new UserSettings;

  let res;
  const resetQuestions = async () => {
    await coreSettings.resetQuestions();
    // handleAuthCheck(res);
  }
//   let openModal = false;
//   let needAuthCheck = false;
//   let authObject = {};

//   const handleAuthCheck = async (res) => {
//     var hasAuthCheck = Object.keys(res.authentication).some(k => res.authentication[k]);

//     if(hasAuthCheck){
//       authObject = res.authentication;
//       openModal = true;
//       needAuthCheck = true;
//       return;
//     }
//   }

  const submitAuthCheck = async () => {
    
  }

</script>
  
<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Verification')}</h5>
  <p>Below information will be used to verify your identity in case you need to regain access to your account.</p>
  
  <div class="col-6">
    
      <div class="mb-3">
        <Input type="text" label={_.GetLabel("First Name")} />
      </div>
      <div class="mb-3">
        <Input type="text" label={_.GetLabel("Last Name")} />
      </div>
      <div class="mb-3 input-group">
        <Input type="email" label={_.GetLabel("Email Address")} />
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
          <Phone label={_.GetLabel("Mobile Phone")} required  />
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
        <Link text={_.GetLabel("Reset Secret Questions")} icon="refresh" iconSize="xxxs" onClick={() => resetQuestions() } />
      </div>
      

      <div class="mb-3">
        <Input type="text" label={_.GetLabel("Email Secret Code")} />
      </div>
      <p class="fs11">
        Anti-phishing code can protect you from phishing attempts and frauds. When set, this code will be included in emails from us. Any other emails without this code are scams.
      </p>

      <Button text={_.GetLabel('Save')} className="px-5 mt-3"/>
    
    </div>
</div>

  <!-- this is auth check modal, which will handle all types of required auth check -->
  {#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication && $SettingsInterface.modal.open }
    <AuthCheckModal bind:open={$SettingsInterface.states.authenticate} bind:data={$SettingsInterface.data.authentication} on:close={() => coreSettings.modalClose() } on:submit={()=> coreSettings.resetQuestions() } />

  {/if}

<style>
  .fs11{
    font-size: 11px;
  }
</style>
  