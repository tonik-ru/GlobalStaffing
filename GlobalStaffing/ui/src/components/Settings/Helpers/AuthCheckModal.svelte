<script lang="ts">
  import { onMount } from "svelte";
  import { Input, ModalHandler, SvgIcon } from "../../../services/elements";
  
  export let openModal;
  export let needToCheck;

  export let authCheck = {
    eventID: null,
    twoFA: null,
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
      <Input type="text" placeholder="Enter Token" bind:value={authCheck.twoFA} componentClass=" s__2 mx-auto text-center border-round " />
      <!-- <input type="text" pattern="[0 - 9] *"   autocomplete="off" placeholder="Token" value=""> -->
      <!-- <input type="hidden" bind:value="{eventID}"> -->
    </div>
  {/if}
</ModalHandler>
{/if}