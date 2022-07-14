<script lang="ts">
	import { hoverClass } from '../../services/utilities/general';
	import { FormatString } from '../../services/utilities/format';
	import { Progress, Button, SvgIcon, ModalHandler, InView } from '../../services/elements';
	import { AccountsInterface } from './services';

	export let data = undefined,
		core = undefined,
		className = '',
		expand = false;

	let modalOpen = false;
</script>

{#if data}
	<div class="trans_p d-flex {expand ? 'inDetails b-r' : 'br-100'} bg-default px-3 py-2 flex-column {className}" use:hoverClass={{ delay: 0 }} class:active={expand}>
		<div class="d-flex flex-row w100 align-items-center justify-content-lg-between">
			<div class="d-flex flex-column w100">
				<div class="lh-1 mb-1">
					<span class="text-muted fs80 lh-1">{FormatString.Date(data.createDate)}</span>
					<span class="text-muted fs80 lh-1"> | {data.Account.name}</span>
				</div>
				<span class="fs90 t-4 lh-1">
					{data.name}
					{#if data.description}
						{data.description}
					{/if}
				</span>
			</div>
			<span
				class="fs90 t-6 ms-auto flex-1"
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
						<SvgIcon icon="warning-red" size="xxxs" />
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
				kind={data.processStateText.toLowerCase() == 'completing' ? 'success' : data.processStateText.toLowerCase() == 'cancelling' || (data && data.lastError) ? 'danger' : 'primary'}
				progress={data.processStateText.toLowerCase() == 'cancelling'
					? 85
					: data.processStateText.toLowerCase() == 'waiting admin confirmation'
					? 30
					: data.processStateText.toLowerCase() == 'preparing'
					? 50
					: data.processStateText.toLowerCase() == 'processing'
					? 70
					: data.processStateText.toLowerCase() == 'completing'
					? 90
					: 25} />
		</InView>
		<div class="d-flex justify-content-between align-items-center transactionExtras">
			<div class="mt-2">
				<span class="fs90 text-muted db lh-1">Status: <span class="t-6">{data.processStateText}</span></span>
				<span class="fs80 text-muted db lh-1 mt-1">ID: {data.ID}</span>
			</div>
			<div class="d-flex flex-row gap-1">
				{#if data.allowCancel}
					<Button text="Cancel" kind="danger round" size="xs" onClick={() => core.cancelTransaction(data.ID)} />
				{/if}
				{#if data.allowExpedite}
					<Button
						text="Expedite"
						data-tip="Push this transaction through immediately (higher rates may apply)"
						kind="primary round"
						size="xs"
						onClick={() => core.expediteTransaction(data.ID)} />
				{/if}
				{#if data.lastError && data.confirmStatus != 2}
					<Button kind="default round" size="xs" text="Help" icon="helpdesk" onClick={() => core.helpClick(data, 'Pending Transactions', 'defaultHelp')} />
				{/if}
			</div>
		</div>
	</div>
{/if}

{#if $AccountsInterface.modals.HelpDeskModal.open && data.ID == $AccountsInterface.modals.HelpDeskModal.Id}
	<ModalHandler type="helpdesk" taskID={2} bind:open={modalOpen} addonData={{ transactionID: data.ID, lastError: data.lastError }} />
{/if}

<style>
	:global(.trans_p) {
		transition: padding 0.1s ease;
	}
	/* :global(body.desktop .trans_p:not(.active)) {
		transform: scale(0.99);
		transition: transform 0.2s ease;
		z-index: 9;
	}
	:global(body.desktop .trans_p:not(.inDetails).hover) {
		transform: scale(1.03);
		z-index: 10;
	} */

	:global(.trans_p:not(.inDetails).hover, .trans_p:not(.inDetails).active) {
		border-radius: 23px !important;
		padding: 15px !important;
	}
	:global(.transactionExtras) {
		visibility: hidden;
		opacity: 0;
		position: relative;
		height: 0px;
		max-height: 0px;
		transition: max-height 0.65s ease, opacity 0.2s ease;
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
