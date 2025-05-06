<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { eTransactionStatus, eTransactionErrorSeverity } from '$lib/services/misc/types';

	export let transaction: Transactions.iTransactionView1 = {} as Transactions.iTransactionView1;
	export let returnStatusType: Transactions.returnStatusType = 'pending';
	export let className = '';
	export let iconSize = 20;
	export let textClass = '';

	$: if (transaction) {
		if (!transaction.lastError) {
			if (transaction.confirmStatus === eTransactionStatus.Cancelled) {
				returnStatusType = 'cancelled';
			} else if (transaction.confirmStatus === eTransactionStatus.Complete) {
				returnStatusType = 'complete';
			} else {
				returnStatusType = 'pending';
			}
		} else {
			if (transaction.lastErrorSeverity === eTransactionErrorSeverity.Error) {
				returnStatusType = 'pending';
			} else {
				returnStatusType = 'error';
			}
		}
	}
</script>

<div class="d-flex flex-row gap-2 lh-1 ai-c ns {className}">
	{#if returnStatusType !== 'error'}
		{#if returnStatusType === 'cancelled'}
			<SvgIcon icon="warning-black" className="text-warning" size={iconSize} />
		{:else if returnStatusType === 'complete'}
			<SvgIcon icon="check-circle-green" size={iconSize} />
		{:else}
			<SvgIcon icon="nopack/animated-fixed-loader" size={iconSize} />
		{/if}
	{:else if transaction.lastErrorSeverity === eTransactionErrorSeverity.Error}
		<SvgIcon icon="warning-red" size={iconSize} />
	{:else if transaction.lastErrorSeverity === eTransactionErrorSeverity.Warning}
		<SvgIcon icon="warning-black" className="text-muted text-warning" size={iconSize} />
	{/if}
	<span class="lh-1 {textClass}">
		{transaction.processStateText ?? 'Preparing Transaction'}
	</span>
</div>
