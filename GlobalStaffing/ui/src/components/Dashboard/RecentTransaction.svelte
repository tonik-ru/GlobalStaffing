<script lang="ts">
	import { hoverClass } from '../../services/utilities/general';
	import { FormatString } from '../../services/utilities/format';
	import { AccountsInterface } from './services';
	import { SvgIcon, Button, ModalHandler, Context } from '../../services/elements';

	export let data = undefined;
	export let core = undefined;
	export let className = '';

	export let expand = false;

	let ref;
	let modalOpen = false;
</script>

{#if data}
	<div bind:this={ref} class="trans_rec {expand ? 'inDetails b-r' : 'br-100'} bg-default px-3 py-2 p-r flex-column {className}" use:hoverClass class:active={expand}>
		<div class="d-flex flex-row w100 align-items-center justify-content-lg-between gap-1">
			<div class="d-flex flex-column w100">
				<div class="lh-1 mb-1">
					<span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
					<span class="text-muted fs80 lh-1">
						| {data.outgoing ? (data.type == 9 ? 'Transfer from:' : data.Account ? 'From:' : 'Outgoing') + ' ' : data.Account ? 'To: ' : 'Incoming'}
						<span class="t-4 text-color">
							{#if data.Account}
								{data.Account.name}
							{/if}
						</span></span>
					{#if data.confirmStatus == 3}
						<span class="text-muted fs80 lh-1"> | Cancelled</span>
					{/if}
				</div>
				<span class="fs90 t-4 lh-1">
					{data.type == 9 ? data.name + ':' : data.name}
					{#if data.description}
						{data.description}
					{/if}
				</span>
			</div>
			<span
				class="fs90 t-6 ms-auto flex-1 text-end"
				data-tip={data.confirmStatus == 3 || (data.lastError && data.confirmStatus != 2)
					? data.confirmStatus == 3 && !data.lastError
						? 'Cancelled'
						: data.lastError
						? data.lastError
						: 'Error Occurred'
					: undefined}
				class:c-p={data.confirmStatus == 3 || data.lastError}>
				<span class="d-flex gap-1 align-items-center">
					<span>
						{data.outgoing ? '-' + FormatString.Currency(data.fromAmountFiat) : FormatString.Currency(data.toAmountFiat)}
					</span>
					{#if data.lastError && data.confirmStatus != 2}
						<!-- if transaction cancelled-->
						<SvgIcon icon="warning-red" size="xxxs" />
					{:else if data.confirmStatus == 3}
						<SvgIcon icon="warning-black" className="text-warning" size="xxxs" />
					{/if}
				</span>
			</span>
			{#if expand}
				<Context
					size="xs"
					className="ms-1 hasTitle"
					kind="white"
					items={[
						{ text: 'Details', onClick: () => core.getReceipt(data.externalPrivateInvoiceID, false) },
						{ text: 'Receipt', onClick: () => core.getReceipt(data.externalPrivateInvoiceID) },
					]}>
					<span class="gs_cm_title d-flex align-items-center w100">
						ID: {data.ID}
					</span>
				</Context>
			{/if}
		</div>

		{#if !expand && (data.externalPrivateInvoiceID || (data.lastError && data.confirmStatus != 2))}
			<div class="transactionExtras d-flex justify-content-between align-items-center">
				<div class="d-flex align-items-center">
					<span class="fs80 text-muted lh-1">
						ID: {data.ID}
					</span>
				</div>
				<div class="d-flex flex-row gap-1">
					{#if data.externalPrivateInvoiceID && !data.lastError}
						{#if data.externalPrivateInvoiceDetails}
							<Button text="Details" kind="default round" size="xs" onClick={() => core.getReceipt(data.externalPrivateInvoiceID, false)} />
						{/if}
						<Button text="Receipt" kind="primary round" size="xs" onClick={() => core.getReceipt(data.externalPrivateInvoiceID)} />
					{/if}
					{#if data.lastError && data.confirmStatus != 2}
						<Button kind="default round" size="xs" text="Help" icon="helpdesk" onClick={() => core.helpClick(data, 'Recent Transactions', 'defaultHelp')} />
					{/if}
				</div>
			</div>
		{/if}
	</div>
{/if}

{#if $AccountsInterface.modals.HelpDeskModal.open && data.ID == $AccountsInterface.modals.HelpDeskModal.Id}
	<ModalHandler
		type="helpdesk"
		taskID={2}
		on:close={() => core.helpClickExit()}
		bind:open={$AccountsInterface.modals.HelpDeskModal.open}
		addonData={{ transactionID: data.ID, lastError: data.lastError }} />
{/if}

<style>
	.trans_rec {
		transition: padding 0.1s ease;
	}
	:global(.trans_rec:not(.inDetails).hover, .trans_rec:not(.inDetails).active) {
		border-radius: 23px !important;
	}
	.transactionExtras {
		visibility: hidden;
		position: relative;
		height: 0px;
		overflow: hidden;
		transition: height 0.15s ease;
	}
	:global(.trans_rec.hover .transactionExtras, .trans_rec.active .transactionExtras) {
		visibility: visible;
		height: 26px;
		margin-top: 2px;
	}

	:global(.trans_p_prog) {
		margin-top: 2px;
		top: 2px;
	}
	:global(.details .trans_p_prog) {
		margin-top: 5px;
	}
</style>
