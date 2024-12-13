<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { Dropdown } from '$lib/services/elements';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { getAccounts } from '../../Dashboard/services';

	export let dataStore: any = [];
	export let size: string = 'lg';
	let items: any[] = [];
	let isMounted = false;
	onMount(async () => {
		await tick();
		if (!$accountsIncludingSub.length) {
			await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true });
		}
		items = $accountsIncludingSub.filter((a) => ((a.isTransferAllowed || a.isPaymentAllowed || a.type == 6 || a.type == 4) && !a.isCreditAccount && !a.multiCoin) || a.subAccount);
		isMounted = true;
	});
</script>

{#if isMounted}
	<Dropdown
		allowInitialRun
		className="wfc minW20 mminW100"
		search
		{size}
		forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
		{items}
		itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
		bind:selectedValue={dataStore.ui.accountID}
		bind:selectedValue2={dataStore.ui.walletAddress}
		bind:selectedValue3={dataStore.ui.accountType}
	/>
{/if}
