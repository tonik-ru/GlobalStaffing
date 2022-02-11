<script lang="ts">
    import { createEventDispatcher } from "svelte";
    import { Input, ModalHandler, SvgIcon } from "../../services/elements";

	const dispatch = createEventDispatcher();

    export let data;
	export let open  = false;

	let authentication:any = {};

	const handleAuthReturn = ()=> {
        data = authentication;
        dispatch("submit");
    }

</script>

{#if data && open}
<ModalHandler type="Modal" on:close on:submit={handleAuthReturn} bind:open actionText='Confirm'>
  
    <div class="s2fa_content text-center">
      <SvgIcon icon="/app/2fa-icon.svg" size="md" className="mb-2" />
      <h2>Authentication Needed</h2>
      {#if data.twoFA}
        <p>Please enter  two-Factor authentication token</p>
        <Input type="text" placeholder="Enter Token" autocomplete="off" bind:value={authentication.twoFA} componentClass=" s__2 mx-auto text-center border-round " />
      {/if}
      
      {#if data.pin }
        <p>Please enter your pin</p>
        <Input type="text" placeholder="PIN" autocomplete="off" bind:value={authentication.pin} componentClass=" s__2 mx-auto text-center border-round " />
      {/if}

      {#if data.sms }
        <p>Please enter</p>
        <Input type="text" placeholder="SMS" autocomplete="off" bind:value={authentication.sms} componentClass=" s__2 mx-auto text-center border-round " />
      {/if}

      {#if data.email }
        <p>Please enter your email</p>
        <Input type="text" placeholder="Email" autocomplete="off" bind:value={authentication.email} componentClass=" s__2 mx-auto text-center border-round " />
      {/if}

	  {#if data.question }
        <p>Question Auth</p>
      {/if}

    </div>
 
</ModalHandler>
{/if}