<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { eTransactionStatuses, eTransactionStatus } from '$lib/services/misc/types';

	export let transaction: iTransactionView1 = {} as iTransactionView1;
</script>

<div class="d-flex flex-row gap-2 ns">
	{#if !transaction.lastError}
		<SvgIcon icon={transaction.processState === eTransactionStatus.Complete ? 'check-circle-green' : 'nopack/animated-fixed-loader'} />
	{:else}
		<SvgIcon icon="warning-red" />
	{/if}
	<span class="t-6">
		{#if transaction.processStateText && transaction.processState === eTransactionStatus.Unknown}
			{transaction.processStateText}
		{:else if eTransactionStatuses[transaction.processState] !== undefined}
			{eTransactionStatuses[transaction.processState]}
		{:else}
			Processing
		{/if}
	</span>
</div>
