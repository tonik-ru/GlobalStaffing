<script lang="ts">
  import { onMount } from "svelte";
  import { Input, ModalHandler, SvgIcon } from "../../../services/elements";
  
  export let openModal;
  export let modalTitle;
  export let needToCheck;

  $: console.log(needToCheck);
  let check = '';

  onMount(() => {
    if(needToCheck){
      if(needToCheck.twoFA){
        check = 'twoFA';
      }
    }
  })

</script>

{#if openModal}
<ModalHandler title={modalTitle} type="Modal" on:close bind:open={openModal} on:submit actionText={check == 'twoFA' ? 'Confirm' : ''}>
  {#if check == 'twoFA' }
    <div class="s2fa_content text-center">
      <SvgIcon icon="/app/2fa-icon.svg" size="md" className="mb-2" />
      <h2>Authentication Needed</h2>
      <p>Please enter  two-Factor authentication token</p>
      <Input type="text" placeholder="Enter Token" componentClass=" s__2 mx-auto text-center border-round " />
      <!-- <input type="text" pattern="[0 - 9] *"   autocomplete="off" placeholder="Token" value=""> -->
      <input type="hidden" id="hEventID" name="hEventID" value="11688">
    </div>
  {/if}
</ModalHandler>
{/if}