<script lang="ts">
	import { eTransactionErrorSeverity, eTransactionType } from '$lib/services/misc/types';
	import { hoverClass } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
	import { AccountsInterface, Transactions } from './services';
	import { TransactionsInterface, transactionDetailsInit } from '../Transactions/services';
	import { SvgIcon, Button, ModalHandler, Currency, Input } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';

	export let data: Transactions.TransactionViewDash;
	export let core: Transactions;
	export let className = '';

	export let expand = false;

	let ref;
	let receiptModal = false;
	// let hovered = false;
</script>

{#if data}
	<div
		bind:this={ref}
		id={'trans_' + data.id}
		class="trans_p recent {expand ? 'inDetails b-r' : 'br-15'} bg-default relative flex-col py-2 ps-3 pe-4 {className} c-p"
		use:hoverClass={{ delay: 0 }}
		on:click={() => transactionDetailsInit(data.id)}
		on:keyup={(e) => e.key === 'Enter' && transactionDetailsInit(data.id)}
		class:active={expand}
		role="button"
		tabindex="0"
	>
		{#key $AccountsInterface.objects.transactions.timestamp}
			<div class="!w-full lg:justify-between maxW100 flex flex-row items-center gap-1">
				<div class="!w-full overflow-h flex flex-1 flex-shrink-1 flex-col">
					<div class="lh-1 mb-1">
						<span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
						<span class="text-muted fs80 lh-1">
							<span class="text-muted fs80 lh-1"> | {data.outgoing || data.type === eTransactionType.Transfer ? data.fromAccountName : data.toAccountName}</span>
						</span>
						{#if data.confirmStatus == 3}
							<span class="text-muted fs80 lh-1">| Cancelled</span>
						{/if}
					</div>
					<span class="fs85 mfs80 t-4 lh-1 nowrap overflow-h flex flex-shrink-1 items-center justify-start gap-1">
						<div class="bg-whitesmoke b-r flex items-center justify-center p-1">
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
					<span class="nowrap flex items-center gap-1">
						<div class="flex flex-col items-end">
							<span class="nowrap lh-1">
								{data.outgoing ? '-' + FormatString.Currency(data.fromAmountFiat) : FormatString.Currency(data.toAmountFiat)}
							</span>
							<span class="lh-1 fs80 t-4 nowrap mt-1">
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
						{#if data.confirmStatus == 3}
							<SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
						{:else if data.lastError && data.confirmStatus !== 2}
							{#if data.lastErrorSeverity === eTransactionErrorSeverity.Info}
								<SvgIcon icon="info" className="bba-primary" size={14} />
							{:else if data.lastErrorSeverity === eTransactionErrorSeverity.Warning}
								<SvgIcon icon="warning-black" className="text-muted text-warning" size={14} />
							{:else}
								<SvgIcon icon="warning-red" size="xxxs" />
							{/if}
						{/if}
					</span>
				</span>

				<!-- {#if expand}
				<Context
					size="xs"
					className="ms-1 hasTitle"
					kind="white"
					items={[
						{ text: _.GetLabel('Details'), onClick: () => core.goToTransactionDetail(data) },
						data.externalPrivateInvoiceID ? { text: `Receipt${data.externalPrivateInvoiceDetails ? ' (simple)' : ''}`, onClick: () => core.getReceipt(data.externalPrivateInvoiceID) } : null,
						data.externalPrivateInvoiceID && data.externalPrivateInvoiceDetails ? { text: 'Receipt (detailed)', onClick: () => core.getReceipt(data.externalPrivateInvoiceID, false) } : null
					]}
				>
					<span class="gs_cm_title flex items-center !w-full">
						ID: {data.ID}
					</span>
				</Context>
			{/if} -->
			</div>
			<span class="l-t50 l-r activity_side_arrow absolute pe-2">
				<SvgIcon icon="arrow-right" className="" size={16} />
			</span>
			<!-- {#if !expand}
			<div class="transactionExtras flex justify-between items-center">
				<div class="flex items-center">
					<span class="fs80 text-muted lh-1">
						ID: {data.ID}
						{#if data.notes}
							| Note: {data.notes}
						{/if}
					</span>
				</div>
				<div class="flex flex-row gap-1">
					<Button text="Details" kind="default round" size="xs" onClick={() => core.goToTransactionDetail(data)} />

					{#if data.externalPrivateInvoiceID && !data.lastError}
						<Button text="Receipt" kind="primary round" size="xs" onClick={async () => (receiptModal = await core.handleGetReceipt(data))} />
					{/if}
					{#if data.lastError && data.confirmStatus != 2}
						<Button kind="default round" size="xs" text="Help" icon="helpdesk" onClick={() => core.helpClick(data, 'Recent Transactions', 'defaultHelp')} />
					{/if}
				</div>
			</div>
		{/if} -->
		{/key}
	</div>
{/if}

{#if $AccountsInterface.modals.HelpDeskModal.open && data.id == $AccountsInterface.modals.HelpDeskModal.Id}
	<ModalHandler
		type="helpdesk"
		taskID={2}
		on:close={() => core.helpClickExit()}
		bind:open={$AccountsInterface.modals.HelpDeskModal.open}
		addonData={{ transactionID: data.id, lastError: data.lastError }}
	/>
{/if}

{#if $AccountsInterface.modals.receiptModal.open && data.id == $AccountsInterface.modals.receiptModal.id}
	<ModalHandler
		title="Edit Note"
		kind="crystal"
		on:submit={() => core.saveNote()}
		on:close={() => core.helpClickExit('notes')}
		bind:open={$AccountsInterface.modals.receiptModal.open}
		actionText="Confirm"
	>
		<div class="px-4">
			<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
		</div>
	</ModalHandler>
{/if}

<!-- {#if receiptModal}
	<ModalHandler title="Select Receipt Type" widget hidePrimaryButton bind:open={receiptModal}>
		<div class="flex flex-row gap-2 items-center justify-center">
			<Button
				text="Simple"
				kind="primary round"
				size="lg"
				onClick={async () => {
					await core.getReceipt(data.externalPrivateInvoiceID);
					receiptModal = false;
				}}
			/>
			<Button
				text="Detailed"
				kind="primary round"
				size="lg"
				onClick={async () => {
					await core.getReceipt(data.externalPrivateInvoiceID, false);
					receiptModal = false;
				}}
			/>
		</div>
	</ModalHandler>
{/if} -->

<style>
</style>
