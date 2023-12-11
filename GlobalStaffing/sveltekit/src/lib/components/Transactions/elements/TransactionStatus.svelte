<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { eTransactionStatuses, eTransactionStatus } from '$lib/services/misc/types';

	export let transaction: iTransactionView1 = {} as iTransactionView1;
	export let returnStatusType: returnStatusType = 'pending';
	export let className = '';

	if (!transaction.lastError) {
		if (transaction.confirmStatus === eTransactionStatus.Cancelled) {
			returnStatusType = 'cancelled';
		} else if (transaction.confirmStatus === eTransactionStatus.Complete) {
			returnStatusType = 'complete';
		} else {
			returnStatusType = 'pending';
		}
	} else {
		returnStatusType = 'error';
	}
</script>

<div class="d-flex flex-row gap-2 ns {className}">
	{#if returnStatusType !== 'error'}
		{#if returnStatusType === 'cancelled'}
			<SvgIcon icon="warning-black" className="text-warning" />
		{:else if returnStatusType === 'complete'}
			<SvgIcon icon="check-circle-green" />
		{:else}
			<SvgIcon icon="nopack/animated-fixed-loader" />
		{/if}
	{:else}
		<SvgIcon icon="warning-red" />
	{/if}
	<span class="t-6">
		{transaction.processStateText}
	</span>
</div>
