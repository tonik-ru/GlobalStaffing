<script lang="ts">
	import { onMount } from 'svelte';
	import { Table } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { Billing, SettingsInterface } from './services';

	const coreSettings = new Billing();

	onMount(async () => {
		await coreSettings.getTransactionFees();
	});
</script>

<Table id="detailsTable">
	<thead>
		<tr>
			<th>Type</th>
			<th>Fee</th>
		</tr>
	</thead>
	{#if $SettingsInterface.data.transactionFees}
		<tbody>
			{#each $SettingsInterface.data.transactionFees as item}
				<tr class="gridRow">
					<td>{_.GetLabel(item.ID)}</td>
					<td>{item.Value}</td>
				</tr>
			{/each}
		</tbody>
	{/if}
</Table>
