<script lang="ts">
	import { eTransactionErrorSeverity, eTransactionType } from '$lib/services/misc/types';
	import { hoverClass } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import { Progress, Button, SvgIcon, ModalHandler, InView, Currency } from '$lib/services/elements';
	import { AccountsInterface, Transactions } from './services';
	import { TransactionsInterface, transactionDetailsInit } from '../Transactions/services';

	export let data: Transactions.TransactionViewDash,
		core: Transactions,
		className = '',
		expand = false;

	const transaction_progress = {
		'waiting admin confirmation': 30,
		preparing: 50,
		processing: 70,
		cancelling: 85,
		completing: 90
	};

	type TransactionProgressKeys = keyof typeof transaction_progress;

	const getProgress = () => {
		return transaction_progress[data.processStateText.toLowerCase() as TransactionProgressKeys] || 25;
	};

	const handleDetails = () => {
		if (window.getSelection()?.toString()) {
			return false;
		}
		transactionDetailsInit(data.id);
	};
</script>

{#if data}
	<div
		class="trans_p d-flex {expand ? 'inDetails b-r' : 'br-15'} bg-default px-3 py-2 flex-column c-p position-relative {className}"
		use:hoverClass={{ delay: 0 }}
		class:active={expand}
		on:click={handleDetails}
		on:keyup={(e) => e.key === 'Enter' && handleDetails()}
		role="button"
		tabindex="0"
	>
		{#key $AccountsInterface.objects.transactions?.timestamp}
			<div class="d-flex flex-row w100 ai-c justify-content-lg-between gap-1 maxW100">
				<div class="d-flex flex-column w100 overflow-h flex-shrink-1 flex-1 flex-shrink-1">
					<div class="lh-1 mb-1">
						<span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
						<span class="text-muted fs80 lh-1"> | {data.outgoing || data.type === eTransactionType.Transfer ? data.fromAccountName : data.toAccountName}</span>
					</div>

					<span class="fs85 mfs80 t-4 lh-1 nowrap overflow-h flex-shrink-1 d-flex ai-c jc-s gap-1 flex-shrink-1">
						<div class="d-flex ai-c jc-c p-1 bg-whitesmoke b-r">
							{#if data.type !== eTransactionType.Transfer}
								<SvgIcon icon="arrowup-strong" size={9} data-tip={data.outgoing ? 'Outgoing' : 'Incoming'} className="opacity-75 {data.outgoing ? '' : 'r180'}" />
							{:else}
								<SvgIcon icon="exchange" size={11} data-tip="Transfer" className="opacity-75" />
							{/if}
						</div>
						{data.displayName}
						<!-- {#if data.type === eTransactionType.Transfer}
							{data.toAccountName}
						{/if} -->
					</span>
				</div>
				<span
					class="fs90 t-6 ms-auto"
					data-tip={data.confirmStatus == 3 || (data.lastError && data.confirmStatus != 2)
						? data.confirmStatus == 3 && !data.lastError
							? 'Cancelled'
							: data.lastError
								? data.lastError
								: 'Error Occurred'
						: undefined}
					class:c-p={data.confirmStatus == 3 || data.lastError}
				>
					<span class="d-flex gap-1 ai-c">
						<div class="d-flex flex-column ai-e">
							<span class="nowrap lh-1">
								{data.outgoing ? '-' + FormatString.Currency(data.fromAmountFiat) : FormatString.Currency(data.toAmountFiat)}
							</span>
							<span class="lh-1 mt-1 fs80 t-4 nowrap">
								{#if data.outgoing}
									{#if data.fromAmount === -100}
										DUST ({data.fromCoinCode})
									{:else}
										<Currency amount={-data.fromAmount} coinCode={data.fromCoinCode} />
									{/if}
								{:else}
									<Currency amount={data.toAmount} coinCode={data.toCoinCode} />
								{/if}
							</span>
						</div>
						{#if data.lastError && data.confirmStatus != 2}
							{#if data.lastErrorSeverity === eTransactionErrorSeverity.Info}
								<SvgIcon icon="info" className="bba-primary" size={14} />
							{:else if data.lastErrorSeverity === eTransactionErrorSeverity.Warning}
								<SvgIcon icon="warning-black" className="text-muted text-warning" size={14} />
							{:else}
								<SvgIcon icon="warning-red" size="xxxs" />
							{/if}
							<!-- if transaction cancelled-->
						{:else if data.confirmStatus == 3}
							<SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
						{/if}
					</span>
				</span>
			</div>

			<InView let:isInView>
				<Progress
					className="trans_p_prog"
					animated={isInView}
					kind={data.processStateText.toLowerCase() == 'completing'
						? 'success'
						: data.processStateText.toLowerCase() == 'cancelling' && data.lastErrorSeverity !== eTransactionErrorSeverity.Error
							? 'warning'
							: data && data.lastError && data.lastErrorSeverity === eTransactionErrorSeverity.Error
								? 'danger'
								: 'primary'}
					progress={getProgress()}
				/>
			</InView>
			<div class="d-flex jc-between ai-c _transactionExtras fs85">
				<div class="mt-2 d-flex flex-row gap-1">
					<span class="fs90 text-muted db lh-1">ID: <span class="t-6">{data.id}</span></span>
					<span class="fs90 text-muted db lh-1">Status: <span class="t-6">{data.processStateText}</span></span>
					<!-- <span class="fs80 text-muted db lh-1 mt-1">ID: {data.ID}</span> -->
				</div>
			</div>
			<span class="position-absolute l-t50 l-r pe-2 activity_side_arrow">
				<SvgIcon icon="arrow-right" className="" size={16} />
			</span>
		{/key}
	</div>
{/if}

{#if $AccountsInterface.modals.HelpDeskModal.open && data.id == $AccountsInterface.modals.HelpDeskModal.Id}
	<ModalHandler type="helpdesk" taskID={2} bind:open={$AccountsInterface.modals.HelpDeskModal.open} addonData={{ transactionID: data.id, lastError: data.lastError }} />
{/if}

<style>
	:global(.trans_p) {
		transition: padding 0.1s ease;
	}
	:global(.trans_p:not(.inDetails).hover, .trans_p:not(.inDetails).active) {
		/* border-radius: 23px !important; */
		padding-right: 30px !important;
		background: var(--bg-default-hover);
	}
	:global(.activity_side_arrow) {
		opacity: 0;
		right: 10px;
		transition: all 0.2s ease;
	}
	:global(.hover .activity_side_arrow) {
		right: 0;
		opacity: 1;
	}
	:global(.transactionExtras) {
		visibility: hidden;
		opacity: 0;
		position: relative;
		height: 0px;
		max-height: 0px;
		transition:
			max-height 0.65s ease,
			opacity 0.2s ease;
	}
	:global(.trans_p.hover .transactionExtras, .trans_p.active .transactionExtras) {
		visibility: visible;
		opacity: 1;
		height: auto;
		max-height: 90px;
		margin-top: 5px;
	}

	:global(.trans_p_prog) {
		margin-top: 2px;
		top: 2px;
	}
	:global(.details .trans_p_prog) {
		margin-top: 5px;
	}
</style>
