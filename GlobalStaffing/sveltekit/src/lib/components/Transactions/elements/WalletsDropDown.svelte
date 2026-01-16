<script lang="ts">
	import { onMount, tick } from 'svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import MultiSelect from '$elements/MultiSelect.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { getAccounts } from '../../Dashboard/services';

	export let dataStore: any = [];
	export let size: string = 'lg';
	export let multiSelect: boolean = false;
	export let label: string = '';
	export let required: boolean = false;
	let items: any[] = [];
	let isMounted = false;
	onMount(async () => {
		await tick();
		if (!$accountsIncludingSub.length) {
			await getAccounts({ forceRerender: false, loader: false, returnIncludingSubAccounts: true, cache: true });
		}
		items = $accountsIncludingSub.filter((a) => ((a.isTransferAllowed || a.isPaymentAllowed) && !a.isCreditAccount && !a.multiCoin) || a.subAccount);
		isMounted = true;
	});
</script>

<!-- itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
bind:selectedValues={dataStore.ui.walletAddresses} -->
{#if isMounted}
	{#if multiSelect}
		<MultiSelect
			label={label && required ? label + ' *' : label}
			className=""
			elementClass="fs95"
			search
			{required}
			{size}
			{items}
			config={{ itemTextKey: 'displayNameDashboard', itemValueKey: 'address' }}
			bind:selectedArray={dataStore.ui.walletAddresses}
		/>
	{:else}
		<Dropdown
			label={label && required ? label + ' *' : label}
			allowInitialRun
			className=""
			search
			{required}
			{size}
			forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
			{items}
			itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
			bind:selectedValue={dataStore.ui.accountID}
			bind:selectedValue2={dataStore.ui.walletAddress}
			bind:selectedValue3={dataStore.ui.accountType}
		/>
	{/if}
{/if}
