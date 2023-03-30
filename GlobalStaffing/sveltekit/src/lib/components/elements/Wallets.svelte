<!--
  BBA Wallets
  Developer: Nejc Fleimisch Bezlaj
  Example of use:
  
-->
<script lang="ts">
	import { Dropdown } from '$lib/services/elements';
	import { availableAssets } from '$lib/services/utilities/stores';
	//import { createEventDispatcher } from 'svelte';

	export let accounts: any = [];
</script>

{#if accounts.length > 0 && $availableAssets}
	<Dropdown size="lg" search {accounts} availableAssets={$availableAssets} {...$$restProps} on:select />
{/if}
