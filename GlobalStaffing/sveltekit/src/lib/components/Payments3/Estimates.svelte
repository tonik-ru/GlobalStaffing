<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eExchangeProviderType, eLargeAmountDirective } from '$lib/services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, Link, Input, Dropdown, SectionReveal, Steps, Slider, Tip, Button, ToggleSwitch, Label, Note, TicketsGroup, Ticket } from '$lib/services/elements';
	import { FormatString, number } from '$lib/services/utilities/format';
	import { eWizardType, PaymentsInterface, type Payments } from './services';
	import DeFiBadge from '$lib/components/Dashboard/components/DeFiBadge.svelte';
	
	import { convertSlippageToAmount } from './Components/RouteSettings.svelte';
	import RouteSettings from './Components/RouteSettings.svelte';

	$: isBankWithdraw =
		($PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.Exchange && $PaymentsInterface.transaction._destinationProfile?.segment == eProfileSegments.Bank) ||
		($PaymentsInterface.ui.settings.isSpritz && $PaymentsInterface.transaction._destinationProfile?.type == eDestinationTypes.SpritzBank);


	
	$: dexImpact =
		$PaymentsInterface.estimate ? (($PaymentsInterface.estimate.lossAmountFiat + $PaymentsInterface.estimate.fromFeesFiat) * 100) /
			$PaymentsInterface.estimate.fromAmountFiatTotal : 0;

	onMount(async () => {
		convertSlippageToAmount($PaymentsInterface.transaction.allowedSlippage, $PaymentsInterface.estimate?.toAmountFiat);
	});

	onDestroy(async () => {});

</script>

{#if $PaymentsInterface.estimate}
	<div class="wiz_transfer_estimate_ft  p0 ">
		<div class="d-flex flex-column gap-2 p-4 mfs90">
			<!-- SENDING -->
			<span class="lh-1 fs90 t-6">Sending</span>
				<div class="d-flex flex-row gap-2 ai-c">
					<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinFrom?.coinCode} />
					<span class="d-flex flex-column lh-1">
						<span class="fs110 lh-sm wb-all">{$PaymentsInterface.transaction._fromAccount?.displayName}</span>
						<span class="fs80">Network: {$PaymentsInterface.estimate.CoinFrom?.network}</span>
						{#if $PaymentsInterface.transaction._fromAccount?.autoReplenish}
							<DeFiBadge style="align-self:start" className="mt-1" />
						{/if}
					</span>

					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.estimate.fromAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.estimate.fromAmount, {
								currency: $PaymentsInterface.estimate.CoinFrom?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1">
							Fee: ~{FormatString.Currency($PaymentsInterface.estimate.fromFeesFiat)}
						</span>
					</div>
				</div>
			</div>
		
			
		<div class="p-r">
			<hr class="p0 m0" />
		</div>

		<div class="d-flex flex-column gap-2 p-4 mfs90">
			<!-- RECEIVING -->
			<span class="lh-1 fs90 t-6">Receiving</span>
			<div class="d-flex flex-row gap-2 ai-c">
				{#if $PaymentsInterface.ui.wizardType == 0}
					<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} />
					<span class="d-flex flex-column lh-1">
						<span class="fs110 lh-sm wb-all">{$PaymentsInterface.transaction._toAccount?.displayName}</span>
						<span class="fs80">Network: {$PaymentsInterface.estimate.CoinTo?.network}</span>
						{#if $PaymentsInterface.transaction._toAccount?.autoReplenish}
							<DeFiBadge style="align-self:start" className="mt-1" />
						{/if}
					</span>
					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.estimate.toAmount, {
								currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1 d-fle ai-c jc-c">
							Fee: ~{FormatString.Currency($PaymentsInterface.estimate.toFees)}
							{#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
								<Button
									icon="refresh"
									size="xxxs"
									kind="default round"
									tip="Refresh Estimate"
									iconSize={10}
									className="p-0"
									style="height:17px;"
									onClick={async () => {
										await $PaymentsInterface.estimateAmountWithLoader(true);
										convertSlippageToAmount;
									}}
								/>
							{/if}
						</span>
						{#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi && $PaymentsInterface.estimate.lossAmountFiat}
							<span class="fs85 t-i lh-1 mt-1">
								<span class="d-flex ai-c jc-e gap-1">
									DEX Loss
									<Tip
										size={12}
										title="DEX Loss"
										text="The DEX Loss is the amount of crypto that is lost in the exchange process. This is due to the fact that the exchange rate is not 1:1. The DEX Loss is calculated based on the current market price of the crypto you are exchanging."
									/>
									~{FormatString.Currency($PaymentsInterface.estimate.lossAmountFiat)}
								</span>
							</span>
							<span class="fs85 t-i lh-1 mt-1">
								<span class="d-flex ai-c jc-e gap-1"
									>Impact <span class="ms-1" class:text-danger={dexImpact > 4} class:text-warning={dexImpact > 1 && dexImpact <= 4}>~{Math.abs(dexImpact).toFixed(2)}% </span>
								</span>
							</span>
						{/if}
					</div>
				{:else if $PaymentsInterface.ui.wizardType === eWizardType.Pay || $PaymentsInterface.ui.wizardType == eWizardType.Withdraw}
					{#if isBankWithdraw}
						<div class="acc_i_c br-100 d-flex ai-c jc-c flex-shrink-0 text-white" style="width:35px; height:35px;">
							<SvgIcon icon="bank" size={16} />
						</div>
					{:else if $PaymentsInterface.ui.settings.isSpritz}
						<span class="d-flex ai-c jc-c bg-primary p-2 br-100">
							<SvgIcon size={14} className="bg-primary-text" icon="bank" />
						</span>
					{:else}
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.estimate.CoinTo?.coinCode} />
					{/if}
					<div class="d-flex flex-column">
						{#if $PaymentsInterface.ui.settings.ignoreRecipient}
							<span class="fs110 lh-1 mb-1">{$PaymentsInterface.transaction._destinationProfile?.toCoinCode}</span>
						{:else}
							<span class="fs110 lh-1 mb-1 wb-all">{$PaymentsInterface.transaction._destinationProfile?.name}</span>
						{/if}
						<!-- {#if isBankWithdraw}
							<span class="db fs85 lh-1 nowrap">
								{$PaymentsInterface.recipient.data.recipients[0].bankAccountNum} |
								{$PaymentsInterface.recipient.data.recipients[0].bankFirstName}
								{$PaymentsInterface.recipient.data.recipients[0].bankLastName}
							</span>
						{:else} -->
						<span class="fs80 lh-1 wb-all overflow-y-h" style="max-height:24px;">
							{#if $PaymentsInterface.ui.settings.isSpritz}
								{$PaymentsInterface.transaction._destinationProfile?.description}
							{:else if $PaymentsInterface.transaction._destinationProfile?.toAddress}
								{$PaymentsInterface.transaction._destinationProfile?.toAddress}
							{:else if !$PaymentsInterface.transaction._destinationProfile?.toAddress && $PaymentsInterface.transaction._dynamicWalletAddress}
								{$PaymentsInterface.transaction._dynamicWalletAddress} (DYNAMIC)
							{/if}
						</span>
						{#if $PaymentsInterface.transaction._destinationProfile?.destinationTransactionNote}
							<span class="fs80 lh-sm wb-all overflow-y-h" style="max-height:24px;">Destination Tag: {$PaymentsInterface.transaction._destinationProfile?.destinationTransactionNote}</span>
						{/if}
						<!-- {/if} -->
					</div>
					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.estimate.toAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.estimate.toAmount, {
								currency: $PaymentsInterface.estimate.CoinTo?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1 d-fle ai-c jc-c">
							Fee: {FormatString.Currency($PaymentsInterface.estimate.toFees)}
							{#if $PaymentsInterface.transaction.exchangeProviderType === eExchangeProviderType.Defi}
								<Button
									icon="refresh"
									size="xxxs"
									kind="default round"
									tip="Refresh Estimate"
									iconSize={10}
									className="p-0"
									style="height:17px;"
									onClick={async () => {
										await $PaymentsInterface.estimateAmountWithLoader(true);
										convertSlippageToAmount;
									}}
								/>
							{/if}
						</span>
					</div>
				{/if}
			</div>
		</div>
	</div>
	
	<div class="d-flex flex-column gap-2 ">
		{#if $PaymentsInterface.estimate.CoinTo?.coinCode === 'XRP' && $PaymentsInterface.estimate.CoinFrom?.coinCode === 'XRP'}
			<div class="wiz_transfer_estimate_ft_nb ">
				<Note title="Incompatible Route" text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer." kind="danger" />
			</div>
		{/if}
	
		<RouteSettings fullMode />
	</div>


{/if}

{#if $PaymentsInterface.modals.transactionDirectiveConfirmation?.modalOpen}
	<Modal
		bind:open={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalOpen}
		kind={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalKind}
		title={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalTitle}
		text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalText}
		validate
		keepOpen={false}
		differentiateCloseClick
		on:clickclose={() => ($PaymentsInterface.transaction.largeAmountDirective = eLargeAmountDirective.None)}
		on:submit={() => $PaymentsInterface.createTransaction(false)}
	>
		<div class="d-flex ai-c flex-column">
			<Label text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.label} />
			<TicketsGroup group="warningChoiceTrans" required bind:value={$PaymentsInterface.transaction.largeAmountDirective} className="d-flex flex-column gap-1">
				{#if $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.choices.length}
					{#each $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData.choices as choice, i}
						<Ticket
							group="warningChoiceTrans"
							value={choice.value}
							selectable
							required
							bind:groupSelectedValue={$PaymentsInterface.transaction.largeAmountDirective}
							on:select={() => console.log('select', i)}
							on:unselect={() => console.log('unselect', i)}
							className="d-flex ai-c jc-s gap-2"
						>
							<div class="d-flex gap-1 jc-s ai-s">
								<input type="radio" name="warningChoiceTrans" bind:group={$PaymentsInterface.transaction.largeAmountDirective} value={choice.value} class="mt-1" />
								{choice.text}
								{#if choice.value === eLargeAmountDirective.Bulk}
									<SvgIcon icon="warning-black" data-tip="Transaction might not succeed. Proceed with caution and at your own discretion." className="text-warning" size={18} />
								{/if}
							</div>
						</Ticket>
					{/each}
				{/if}
			</TicketsGroup>
		</div>
	</Modal>
{/if}

{#if $PaymentsInterface.modals.defiDustingDirective}
	<Modal
		bind:open={$PaymentsInterface.modals.defiDustingDirective.modalOpen}
		kind={$PaymentsInterface.modals.defiDustingDirective.modalKind}
		title={$PaymentsInterface.modals.defiDustingDirective.modalTitle}
		text={$PaymentsInterface.modals.defiDustingDirective.modalText}
		differentiateCloseClick
		width={450}
		keepOpen={false}
		on:submit={$PaymentsInterface.modals.defiDustingDirective.modalOnSubmit}
	>
		<div class="d-flex ai-c flex-column">
			<Label text="Prefilled Amount" />
			<span class="fs120 t-6"
				>{FormatString.Currency($PaymentsInterface.modals.defiDustingDirective.modalData?.newFromAmountCoin, {
					forceCrypto: true,
					currency: $PaymentsInterface.transaction.fromCoin.coinCode
				})}</span
			>
			<span>~{FormatString.Currency($PaymentsInterface.modals.defiDustingDirective.modalData?.newFromAmountFiat)}</span>
		</div>
	</Modal>
{/if}


<style>
	.acc_i_c {
		background-color: #0d64d6;
	}

	:global(.wiz_am_sw) {
		position: absolute;
		top: calc(50% - 25px);
		right: 0;
	}

	.wiz_transfer_estimate_ft {
		border: 1px solid var(--border-color);
		border-radius: 25px;
		width: 100%;
	}

	.wiz_transfer_estimate_ft_nb {
		width: 100%;
	}

	.wiz_t_estimate_tbl td {
		padding: 3px;

		min-height: 40px;
		height: 40px;
	}

	@media (min-width: 992px) {
		.wiz_t_estimate_tbl_wrp {
			width: 100%;
			max-width: 450px;
		}
		.wiz_t_estimate_tbl td + td {
			max-width: 180px;
		}
	}

	@media (max-width: 991px) {
		.wiz_t_estimate_tbl_wrp {
			width: 100%;
			max-width: 95%;
		}
		.wiz_t_estimate_tbl {
			display: flex;
			flex-direction: column;
		}
		.wiz_t_estimate_tbl tr {
			display: flex;
			flex-direction: column;
		}
		.wiz_t_etbl_lbl {
			font-size: 11px !important;
		}
		.wiz_t_estimate_tbl td {
			height: auto;
			min-height: 0;
			padding: 3px !important;
		}
		.wiz_t_estimate_tbl td:not(.wiz_t_etbl_lbl) {
			padding-bottom: 10px !important;
		}
	}
</style>
