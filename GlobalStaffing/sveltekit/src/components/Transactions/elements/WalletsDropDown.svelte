<script lang="ts">
	import { Dropdown } from '../../../services/elements';
	import { accountsIncludingSub } from '../../../services/utilities/stores';
	export let TransactionsInterface: any;

	const items = $accountsIncludingSub.filter((a: any) => ((a.isTransferAllowed || a.isPaymentAllowed || a.type == 6 || a.type == 4) && !a.isCreditAccount && !a.multiCoin) || a.subAccount);
</script>

<Dropdown
	className="wfc minW20 mminW100"
	search
	forceDefault={[{ displayNameShort: 'All Wallets', id: 'all' }]}
	items={items}
	itemsConstructor="text:displayNameShort,value:id,value2:address,value3:type"
	bind:selectedValue={TransactionsInterface.ui.accountID}
	bind:selectedValue2={TransactionsInterface.ui.walletAddress}
	bind:selectedValue3={TransactionsInterface.ui.accountType} />
