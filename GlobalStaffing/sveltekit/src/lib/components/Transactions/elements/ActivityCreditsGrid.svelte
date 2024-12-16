<script lang="ts">
	import GridMinimal from '$lib/components/elements/DataGrid/GridEditable.svelte';
	import { Row, Cell } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { cTransactionType } from '$lib/services/misc/types';
	import { device } from '$lib/services/utilities/general';

	export let items: iTransactionView1[];

	const getETransactionType = (item: any) => {
		return cTransactionType[item.type as Transactions.cTransactionTypeKeys];
	};
</script>

<GridMinimal {items} gutter={3} let:item>
	<Row>
		<Cell spread={12} spreadBySize={{ lg: 1 }} className="fs90 ">
			{FormatString.DateWithTime(item.createDate)}
		</Cell>
		<Cell spread={1}>
			<span class="text-center">
				{#if item.type !== 9 && item.toWalletBB && !item.toWalletBB.startsWith('card:') && !item.toWalletBB.startsWith('DebitCard:')}
					{getETransactionType(item)}
					<br />
					<span class="fs90">({item.toWalletBB.slice(-4)})</span>
				{:else}
					{getETransactionType(item)}
				{/if}
			</span>
		</Cell>

		<Cell spread={4}>
			{#if item.description !== ''}
				{#if item.agreement !== ''}
					{item.name}
					<br />
					<span class="muted smaller">{item.description}</span>
					<br />
					<span class="muted smaller">{item.agreement}</span>
				{:else}
					{item.name}
					<br />
					<span class="muted smaller">{item.description}</span>
				{/if}
			{:else if item.agreement !== ''}
				{item.name}
				<br />
				<span class="muted smaller">{item.agreement}</span>
			{:else}
				{item.name}
			{/if}
		</Cell>
		<Cell spread={2}>{FormatString.Currency(item.runningBalance)}</Cell>
	</Row>
</GridMinimal>
