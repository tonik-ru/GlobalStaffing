<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { eTransactionStatus, eTransactionErrorSeverity } from '$lib/services/misc/types';
	import SpinLoader from '$components/loaders/SpinLoader.svelte';
	import CanvasOrbLoader from '$components/loaders/CanvasOrbLoader.svelte';

	export let transaction: Transactions.iTransactionView1 = {} as Transactions.iTransactionView1;
	export let returnStatusType: Transactions.returnStatusType = 'pending';
	export let className = '';
	export let iconSize = 20;
	export let textClass = '';
	export let mode: 'list' | 'grid' = 'list';
	export let loaderPosition: 'left' | 'right' = 'left';
	export let strongVisuals: boolean = false;
	export let minimal: boolean = false;

	$: if (transaction) {
		if (transaction.confirmStatus === eTransactionStatus.Cancelled) {
			returnStatusType = 'cancelled';
		} else if (transaction.confirmStatus === eTransactionStatus.Complete) {
			returnStatusType = 'complete';
		} else if (transaction.lastError) {
			if (transaction.lastErrorSeverity === eTransactionErrorSeverity.Error && mode === 'list') {
				returnStatusType = 'error';
			} else if (transaction.lastErrorSeverity > 1) {
				returnStatusType = 'error';
			}
		} else {
			returnStatusType = 'pending';
		}
	}
	$: statusBorderClass = returnStatusType === 'complete' ? 'b-success b-2' : returnStatusType === 'cancelled' ? 'b-warning b-2' : returnStatusType === 'error' ? 'b-danger b-2' : 'b-2 b-transparent';
</script>

<div
	class="lh-sm ns relative flex min-w-0 flex-row items-center overflow-hidden {mode === 'grid' ? 'maxW100 w-full!' : ''} {className} {strongVisuals ? statusBorderClass : ''} {strongVisuals
		? 'b-r p-2'
		: ''}"
>
	<div class="z2 relative flex w-full! min-w-0 flex-row items-center gap-1.5 {loaderPosition === 'right' ? 'flex-row-reverse' : ''}">
		{#if returnStatusType !== 'error'}
			{#if returnStatusType === 'cancelled' && mode === 'list'}
				<SvgIcon icon="warning-black" className="text-warning" size={iconSize} />
			{:else if returnStatusType === 'complete'}
				<SvgIcon icon="check-circle-green" size={iconSize} />
			{:else if returnStatusType === 'pending'}
				<!-- <SvgIcon icon="nopack/animated-fixed-loader" size={iconSize} /> -->
				<SpinLoader size={iconSize} />
			{/if}
		{:else if transaction.lastErrorSeverity === eTransactionErrorSeverity.Error}
			<SvgIcon icon="warning-red" size={iconSize} />
		{:else if transaction.lastErrorSeverity === eTransactionErrorSeverity.Warning}
			<SvgIcon icon="warning-black" className="text-muted text-warning" size={iconSize} />
		{/if}
		<span class="lh-sm {textClass} flex min-w-0 flex-1 flex-col overflow-hidden">
			<span>
				{transaction.processStateText ?? 'Preparing Transaction'}
			</span>
			{#if transaction.lastError && mode === 'grid' && !minimal}
				<span class="text-muted fs90 lh-sm text-capitalize block truncate" data-tip={transaction.lastError}>
					{transaction.lastError}
				</span>
			{/if}
		</span>
	</div>

	<slot />

	{#if strongVisuals}
		{#if returnStatusType === 'pending'}
			<CanvasOrbLoader className="absolute" style="top: -50px; left:-30px; z-index: 0;" opacity={0.2} size={250} speed={50} />
		{/if}
	{/if}
</div>
