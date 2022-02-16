<script lang="ts">
    import { createEventDispatcher } from "svelte";
    import { Input, ModalHandler, SvgIcon } from "../../services/elements";

	const dispatch = createEventDispatcher();

    export let data;
	export let open  = false;

	let authentication:any = {};
	let message = 'Please enter ';
	let answers = {};

	const handleAuthReturn = ()=> {
		authentication = {...authentication, ...answers};
        data = authentication;
        dispatch("submit");
    }
	if(data){
		if(data.twoFA){
			message += 'Two-factor authentication code, ';
		}
		if(data.email){
			message += 'Email verification code, ';
		}
		if(data.pass){
			message += 'Your Password, ';
		}
		if(data.sms){
			message += 'SMS verification code, ';
		}
		if(data.question){
			message += 'Security questions answers, ';
		}
		message = message.slice(0, -2);
	}

</script>

{#if data && open}
<ModalHandler type="Modal" on:close on:submit={handleAuthReturn} bind:open actionText='Confirm'>
  
    <div class="s2fa_content text-center">
      <SvgIcon icon="/app/2fa-icon.svg" size="md" className="mb-2" />
      <h2>Authentication Needed</h2>
	  <p>{message || ''}</p>
	  <hr>
	  {#if data.question }
		{#if data.questionList}
			{#each data.questionList as question,index}
				<div class="mb-2">
					<p>{question}</p>
					<Input type="text" placeholder="Answer" autocomplete="off" bind:value={answers['a'+(index+1)]} componentClass=" s__2 mx-auto text-center border-round mb-2" />
				</div>
			{/each}
			<hr>
		{/if}
      {/if}
	  
      {#if data.twoFA}
        <Input type="text" placeholder="Enter Token" autocomplete="off" bind:value={authentication.twoFA} componentClass=" s__2 mx-auto text-center border-round mb-2" />
      {/if}
      
      {#if data.pin }
        <Input type="text" placeholder="PIN Code" autocomplete="off" bind:value={authentication.pin} componentClass=" s__2 mx-auto text-center border-round mb-2" />
      {/if}

      {#if data.sms }
        <Input type="text" placeholder="SMS Code" autocomplete="off" bind:value={authentication.sms} componentClass=" s__2 mx-auto text-center border-round mb-2" />
      {/if}

      {#if data.email }
        <Input type="text" placeholder="Email Code" autocomplete="off" bind:value={authentication.email} componentClass=" s__2 mx-auto text-center border-round mb-2" />
      {/if}
	  {#if data.pass }
		<Input type="password" placeholder="Password" autocomplete="off" bind:value={authentication.pass} componentClass=" s__2 mx-auto text-center border-round mb-2" />
	  {/if}

    </div>
 
</ModalHandler>
{/if}