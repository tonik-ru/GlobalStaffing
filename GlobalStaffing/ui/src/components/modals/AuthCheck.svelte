<script lang="ts">
  import { onMount } from "svelte";
  import { Input, ModalHandler, SvgIcon } from "../../services/elements";
  
  export let openModal;
  export let needToCheck;

  export let authCheck = {
    eventID: null,
    twoFA: null,
    pin: false,
    sms: false,
    email: false,
    question: false,
    pass: false,
  };

  $: console.log(needToCheck);
  let check = '';

  $: {
    authCheck.eventID = needToCheck.eventID;
  }

  onMount(() => {
    if(needToCheck){
      if(needToCheck.twoFA){
        check = 'twoFA';
      }
      if(needToCheck.pin){
        check = 'pin';
      }
      if(needToCheck.sms){
        check = 'sms';
      }
      if(needToCheck.email){
        check = 'email';
      }
      if(needToCheck.question){
        check = 'question';
      }
      if(needToCheck.pass){
        check = 'pass';
      }
    }
  })

</script>

{#if openModal}
<ModalHandler type="Modal" on:close bind:open={openModal} on:submit actionText={check == 'twoFA' ? 'Confirm' : ''}>
  {#if check == 'twoFA' }
    <div class="s2fa_content text-center">
      <SvgIcon icon="/app/2fa-icon.svg" size="md" className="mb-2" />
      <h2>Authentication Needed</h2>
      <p>Please enter  two-Factor authentication token</p>
      <Input type="text" placeholder="Enter Token" autocomplete="off" bind:value={authCheck.twoFA} componentClass=" s__2 mx-auto text-center border-round " />
    </div>
  {/if}
  {#if check == 'pin' }
    <div class="s2fa_content text-center">
      
    </div>
  {/if}
  {#if check == 'sms' }
    <div class="s2fa_content text-center">
      
    </div>
  {/if}
  {#if check == 'email' }
    <div class="s2fa_content text-center">
      
    </div>
  {/if}
  {#if check == 'question' }
    <div class="s2fa_content text-center">
      
    </div>
  {/if}
  {#if check == 'pass' }
    <div class="s2fa_content text-center">
      
    </div>
  {/if}
</ModalHandler>
{/if}