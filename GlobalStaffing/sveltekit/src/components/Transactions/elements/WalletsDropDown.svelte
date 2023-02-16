<script lang="ts">
	import { onMount } from 'svelte';
	import { Dropdown } from '../../../services/elements';

	export let data: { accountID: string; walletAddress: string; accountType: number };
	export let items: any[];
</script>

<Dropdown
	className="wfc minW20 mminW100"
	search
	forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
	{items}
	itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
	bind:selectedValue={data.accountID}
	bind:selectedValue2={data.walletAddress}
	bind:selectedValue3={data.accountType}
/>
