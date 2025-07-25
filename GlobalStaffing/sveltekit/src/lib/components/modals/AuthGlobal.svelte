<script lang="ts">
	import AuthCheck from './AuthCheck.svelte';
	import { authenticate, authenticateReset } from '$lib/services/utilities/stores';
</script>

{#if $authenticate.open}
	<AuthCheck
		isGlobalAuth={true}
		bind:open={$authenticate.open}
		bind:globalAuthPayload={$authenticate.payload}
		bind:globalAuthResponse={$authenticate.response}
		on:submit={$authenticate.OnSubmitRun}
		on:clickclose={() => {
			authenticateReset();
		}}
	/>
{/if}
