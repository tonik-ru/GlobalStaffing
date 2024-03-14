<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eExchangeProviderType, eLargeAmountDirective } from '$lib/services/misc/types';
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, Link, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ToggleSwitch, Label, Note, TicketsGroup, Ticket } from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import { PaymentsInterface, type Payments, SpritzApp } from './services';
	import DeFiBadge from '$lib/components/Dashboard/components/DeFiBadge.svelte';

	export let payments: Payments;

	$: isBankWithdraw =
		$PaymentsInterface.profile.data?.type == eDestinationTypes.Withdraw ||
		$PaymentsInterface.profile.data?.type == eDestinationTypes.Wire ||
		($PaymentsInterface.profile.data?.type == eDestinationTypes.Exchange && $PaymentsInterface.profile.data?.segment == eProfileSegments.Bank);

	// $: isWalletToWallet = $PaymentsInterface.profile.data?.type == eDestinationTypes.Wallet || $PaymentsInterface.profile.data.id <= 0 || $PaymentsInterface.profile.data.id === undefined;

	let defiTradingWalletInfoModal = false;

	onMount(async () => {
		convertSlippageToAmount($PaymentsInterface.transactionInput.allowedSlippage, $PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiat);
	});

	onDestroy(async () => {});

	const convertSlippageToAmount = (slippage, amount) => {
		return ($PaymentsInterface.transactionInput._convertedSlippageToAmount = amount * (slippage / 100));
	};

	let hscTmr;
	let hscValue;
	const handleSlippageChange = async (instant = false) => {
		if ($PaymentsInterface.transactionInput.allowedSlippage === hscValue) return;
		clearTimeout(hscTmr);
		hscTmr = setTimeout(
			async () => {
				await payments.estimateAmount(true);
				convertSlippageToAmount($PaymentsInterface.transactionInput.allowedSlippage, $PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmountFiat);
				hscValue = $PaymentsInterface.transactionInput.allowedSlippage;
			},
			instant ? 1 : 800
		);
	};
</script>

{#if $PaymentsInterface.objects.transactionSettings?.transferEstimate}
	<div class="wiz_transfer_estimate_ft dmaxW90 p0 mx-auto">
		<div class="d-flex flex-column gap-2 p-4 mfs90">
			<!-- SENDING -->
			<span class="lh-1 fs90 t-6">Sending</span>
			<div class="d-flex flex-row gap-2 ai-c">
				<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom?.coinCode} />
				<span class="d-flex flex-column lh-1">
					<span class="fs110 lh-sm wb-all">{$PaymentsInterface.objects.transactionSettings.fromAccount?.displayName}</span>
					<span class="fs80">Network: {$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom?.network}</span>
					{#if $PaymentsInterface.objects.transactionSettings.fromAccount?.autoReplenish}
						<DeFiBadge style="align-self:start" className="mt-1" />
					{/if}
				</span>

				<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
					<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmountFiatTotal)}</h6>
					<span class="fs100 t-6 lh-1">
						{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmount, {
							currency: $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.coinCode,
							forceCrypto: true
						})}
					</span>
					<span class="fs85 t-i lh-1 mt-1">
						Fee: ~{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromFeesFiat)}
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
					<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode} />
					<span class="d-flex flex-column lh-1">
						<span class="fs110 lh-sm wb-all">{$PaymentsInterface.objects.transactionSettings.toAccount?.displayName}</span>
						<span class="fs80">Network: {$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.network}</span>
						{#if $PaymentsInterface.objects.transactionSettings.toAccount?.autoReplenish}
							<DeFiBadge style="align-self:start" className="mt-1" />
						{/if}
					</span>
					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmount, {
								currency: $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1 d-fle ai-c jc-c">
							Fee: ~{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toFees)}
							{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi}
								<Button
									icon="refresh"
									size="xxxs"
									kind="default round"
									tip="Refresh Estimate"
									iconSize={10}
									className="p-0"
									style="height:17px;"
									onClick={async () => {
										await payments.estimateAmount(true);
										convertSlippageToAmount;
									}}
								/>
							{/if}
						</span>
						{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi && $PaymentsInterface.objects.transactionSettings.transferEstimate.lossAmountFiat}
							<span class="fs85 t-i lh-1 mt-1">
								<span class="d-flex ai-c jc-e gap-1">
									DEX Loss
									<Tip
										size={12}
										title="DEX Loss"
										text="The DEX Loss is the amount of crypto that is lost in the exchange process. This is due to the fact that the exchange rate is not 1:1. The DEX Loss is calculated based on the current market price of the crypto you are exchanging."
									/>
									~{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.lossAmountFiat)}
								</span>
							</span>
						{/if}
					</div>
				{:else if $PaymentsInterface.ui.wizardType == 1 || $PaymentsInterface.ui.wizardType == 2}
					{#if isBankWithdraw}
						<div class="acc_i_c br-100 d-flex ai-c jc-c flex-shrink-0 text-white" style="width:35px; height:35px;">
							<SvgIcon icon="bank" size={16} />
						</div>
					{:else if $PaymentsInterface.ui.isSpritz}
						<!-- <Image src={$SpritzApp.spritzConstructor.institutionSelected.Value2} width={28} height={28} /> -->
						<span class="d-flex ai-c jc-c bg-primary p-2 br-100">
							<SvgIcon size={14} className="bg-primary-text" icon="bank" />
						</span>
					{:else}
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode} />
					{/if}
					<div class="d-flex flex-column">
						{#if $PaymentsInterface.ui.ignoreRecipient}
							<span class="fs110 lh-1 mb-1">{$PaymentsInterface.profile.data.toCoinCode}</span>
						{:else}
							<span class="fs110 lh-1 mb-1 wb-all">{$PaymentsInterface.profile.data.name}</span>
						{/if}
						{#if isBankWithdraw}
							<span class="db fs85 lh-1 nowrap">
								{$PaymentsInterface.recipient.data.recipients[0].bankAccountNum} |
								{$PaymentsInterface.recipient.data.recipients[0].bankFirstName}
								{$PaymentsInterface.recipient.data.recipients[0].bankLastName}
							</span>
						{:else}
							<span class="fs80 lh-1 wb-all overflow-y-h" style="max-height:24px;">
								{#if $PaymentsInterface.ui.isSpritz}
									{$PaymentsInterface.profile.data.description}
								{:else if $PaymentsInterface.profile.data.toAddress}
									{$PaymentsInterface.profile.data.toAddress}
								{:else if !$PaymentsInterface.profile.data.toAddress && $PaymentsInterface.ui.dynamicWalletAddress}
									{$PaymentsInterface.ui.dynamicWalletAddress} (DYNAMIC)
								{/if}
							</span>
							{#if $PaymentsInterface.profile.data.destinationTransactionNote}
								<span class="fs80 lh-sm wb-all overflow-y-h" style="max-height:24px;">Destination Tag: {$PaymentsInterface.profile.data.destinationTransactionNote}</span>
							{/if}
						{/if}
					</div>
					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmount, {
								currency: $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1 d-fle ai-c jc-c">
							Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toFees)}
							{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi}
								<Button
									icon="refresh"
									size="xxxs"
									kind="default round"
									tip="Refresh Estimate"
									iconSize={10}
									className="p-0"
									style="height:17px;"
									onClick={async () => {
										await payments.estimateAmount(true);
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

	{#if $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode === 'XRP' && $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.coinCode === 'XRP'}
		<div class="wiz_transfer_estimate_ft_nb dmaxW90 p0 mx-auto">
			<Note title="Incompatible Route" text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer." kind="danger" />
		</div>
	{/if}

	<div class="wiz_t_estimate_tbl_wrp d-flex flex-column mx-auto mt-4">
		<table class="wiz_t_estimate_tbl w100">
			{#if !$PaymentsInterface.objects.exchangeTypes.directRoute && $PaymentsInterface.objects.exchangeTypes.exchangeTypes.length}
				<tr>
					<td class="wiz_t_etbl_lbl t-6 fs90">Exchange Type:</td>
					<td class="ps-3">
						<Dropdown
							size="sm"
							items={$PaymentsInterface.objects.exchangeTypes.exchangeTypes}
							itemsConstructor="text:Value,value:ID"
							itemSelectedKey="Selected"
							required
							bind:selectedValue={$PaymentsInterface.transactionInput.exchangeProviderType}
							on:select={async () => {
								await payments.estimateAmount(true);
								convertSlippageToAmount;
							}}
						/>
					</td>
				</tr>
				{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90">Allowed Slippage:</td>
						<td class="ps-3">
							<div class="d-flex p-r">
								<Input
									size="sm"
									className="flex-2"
									componentClass="btr0 bbr0"
									inputmode="decimal"
									required
									bind:valueUnmasked={$PaymentsInterface.transactionInput.allowedSlippage}
									format="%"
									max={100}
									on:maskUpdated={() => handleSlippageChange()}
									onBlur={() => handleSlippageChange(true)}
								/>
								<div class="px-2 d-flex ai-c jc-c gap-2 bg-default b-1 b-r btl0 bbl0 flex-1 fs90 t-6 bl-0">
									~{FormatString.Currency($PaymentsInterface.transactionInput._convertedSlippageToAmount)}
								</div>
							</div>
						</td>
					</tr>
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90 align-vt pt-25">Allowed Retries:</td>
						<td class="ps-3">
							<Dropdown
								size="sm"
								items={$PaymentsInterface.ui.transactionSettings.allowedRetries}
								required
								bind:selectedValue={$PaymentsInterface.transactionInput.allowedRetries}
								on:select={async () => {
									// await payments.estimateAmount(true);
									convertSlippageToAmount;
								}}
							/>
							{#if $PaymentsInterface.transactionInput.allowedRetries > 1}
								<span class="fs75 text-muted db text-center lh-sm pt-1"
									>Each retry incurs an extra ~{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromFeesFiat)} fee</span
								>
							{/if}
						</td>
					</tr>
				{/if}
				{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.UserExchange && $PaymentsInterface.objects.exchangeTypes.exchangeProviders.length}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90">Exchange User App:</td>
						<td class="ps-3">
							<Dropdown
								size="sm"
								items={$PaymentsInterface.objects.exchangeTypes.exchangeProviders}
								itemsConstructor="text:Value,value:ID"
								itemSelectedKey="Selected"
								required
								bind:selectedValue={$PaymentsInterface.transactionInput.exchangeProviderAppID}
								on:select={() => payments.estimateAmount(true)}
							/>
						</td>
					</tr>
				{/if}
			{:else if !$PaymentsInterface.objects.exchangeTypes.directRoute && !$PaymentsInterface.objects.exchangeTypes.exchangeTypes.length}
				<tr>
					<td colspan="2">
						<div class="d-flex ai-c jc-c js-c gap-2">
							<SvgIcon icon="warning-red" />
							<span class="t-6 fs110">Exchange provider is not available</span>
						</div>
					</td>
				</tr>
			{/if}

			{#if $PaymentsInterface.objects.exchangeTypes.directRoute || (!$PaymentsInterface.objects.exchangeTypes.directRoute && $PaymentsInterface.objects.exchangeTypes.exchangeTypes.length)}
				{#if isBankWithdraw}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90">Wire Note:</td>
						<td class="text-start text-lg-end ps-3">
							<Input componentClass="line text-start text-lg-end" placeholder="Add your note..." size="sm" bind:value={$PaymentsInterface.transactionInput.wireNote} />
						</td>
					</tr>
				{/if}
				{#if !$PaymentsInterface.objects.transactionSettings.fromAccount?.autoReplenish && (!$PaymentsInterface.objects.transactionSettings.fromAccount?.isBB || ($PaymentsInterface.objects.transactionSettings.fromAccount?.isBB && $PaymentsInterface.objects.transactionSettings.toAccount?.isBB))}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90">Transfer Speed:</td>
						<td class="ps-3">
							{#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.objects.transactionSettings.fromAccount?.isBB && $PaymentsInterface.objects.transactionSettings.toAccount?.isBB}
								<SvgIcon icon="app/pay-bill" size={18} /> Instant
							{:else}
								<Dropdown
									size="sm"
									items={[
										{ text: 'Fast', value: 3 },
										{ text: 'Immediate', value: 10 }
									]}
									bind:selectedValue={$PaymentsInterface.transactionInput.speed}
									on:select={() => payments.estimateAmount(true)}
								/>
								<!-- {#if $PaymentsInterface.transactionInput.speed == 3}
								Fast
							{:else if $PaymentsInterface.transactionInput.speed == 10}
								<SvgIcon icon="fire" size={18} /> Immediate
							{/if} -->
							{/if}
						</td>
					</tr>
				{/if}
				{#if $PaymentsInterface.transactionInput.gurantee}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90">Guarantee Rate:</td>
						<td class="text-start text-lg-start ps-3">
							<SvgIcon size={18} icon="check-circle-green" />
						</td>
					</tr>
				{/if}
				{#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.objects.transactionSettings.fromAccount?.isBB && $PaymentsInterface.objects.transactionSettings.toAccount?.isBB}
					<tr>
						<td class="wiz_t_etbl_lbl t-6 fs90" style="vertical-align:middle">
							<SvgIcon size={14} icon="app/pay-bill" />BB Transfer: <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." />
						</td>
						<td class="text-start text-lg-start ps-3">
							<SvgIcon size={18} icon="check-circle-green" />
						</td>
					</tr>
				{/if}
			{/if}
		</table>

		{#if !$PaymentsInterface.objects.transactionSettings.fromAccount?.autoReplenish && $PaymentsInterface.transactionInput.speed === 10 && $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.Defi && !$PaymentsInterface.objects.transactionSettings.fromAccount?.isBB}
			<div class="mt-3">
				<div class="bg-lightgrey b-r p-3 d-flex flex-column gap-1">
					<span class="d-flex ai-s gap-1">
						<SvgIcon icon="warning-black" className=" text-warning" size={18} />
						<div class="d-flex flex-column">
							<span class="fs100 t-6 lh-1 mb-2"
								>Switching To Trading Wallet <Link
									className="d-inline-flex float-end fs90 t-4"
									kind="default"
									icon="info"
									size="xs"
									iconSize={10}
									text="More"
									onClick={() => (defiTradingWalletInfoModal = true)}
								/></span
							>
							<span class="fs90 mb-3 lh-sm">Selecting "Immediate" speed on DeFi converts your paying wallet into a DeFi optimized trading wallet. </span>

							<ToggleSwitch required className="fs90" label="I agree and wish to proceed" />
						</div>
					</span>
				</div>
			</div>
		{/if}
	</div>
{/if}

{#if $PaymentsInterface.modals.transactionDirectiveConfirmation}
	<Modal
		bind:open={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalOpen}
		kind={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalKind}
		title={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalTitle}
		text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalText}
		validate
		differentiateCloseClick
		keepOpen={false}
		on:clickclose={() => ($PaymentsInterface.transactionInput.largeAmountDirective = eLargeAmountDirective.None)}
		on:submit={() => payments.createTransaction(false)}
	>
		<div class="d-flex ai-c flex-column">
			<Label text={$PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.label} />
			<TicketsGroup group="warningChoiceTrans" required bind:value={$PaymentsInterface.transactionInput.largeAmountDirective} className="d-flex flex-column gap-1">
				{#if $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData?.choices.length}
					{#each $PaymentsInterface.modals.transactionDirectiveConfirmation.modalData.choices as choice, i}
						<Ticket
							group="warningChoiceTrans"
							value={choice.value}
							selectable
							required
							bind:groupSelectedValue={$PaymentsInterface.transactionInput.largeAmountDirective}
							on:select={() => console.log('select', i)}
							on:unselect={() => console.log('unselect', i)}
							className="d-flex ai-c jc-s gap-2"
						>
							<div class="d-flex gap-1 jc-s ai-s">
								<input type="radio" name="warningChoiceTrans" bind:group={$PaymentsInterface.transactionInput.largeAmountDirective} value={choice.value} class="mt-1" />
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
					currency: $PaymentsInterface.transactionInput.fromCoin.coinCode
				})}</span
			>
			<span>~{FormatString.Currency($PaymentsInterface.modals.defiDustingDirective.modalData?.newFromAmountFiat)}</span>
		</div>
	</Modal>
{/if}

{#if defiTradingWalletInfoModal}
	<Modal bind:open={defiTradingWalletInfoModal} kind="message" title="DeFi Trading Wallets">
		<p>
			To facilitate transactions through DeFi smart contracts, authorization to withdraw funds from the wallet must be extended to the DeFi protocol. Once authorized, it's important to note that a
			compromised DeFi protocol could potentially withdraw funds at any time.
		</p>

		<p>Withdrawal permissions can be altered at will; however, modifying these permissions involves both time and incurs transaction fees, commonly referred to as gas fees.</p>

		<p>
			For enhanced security, our system employs a proxy wallet strategy. This involves granting the withdrawal permission to a proxy wallet, which then interacts with the DeFi protocol on your behalf.
			This method safeguards your primary wallet but may result in slower transaction times and slightly higher costs, due to the necessity of transferring funds to the proxy wallet before any
			withdrawal by the DeFi protocol can occur.
		</p>

		<p>
			The <b>"DeFi Optimized"</b>
			<DeFiBadge /> wallet option maintains permanent withdrawal permissions until explicitly revoked by the user. This feature facilitates quicker transactions and reduces costs by compromising on security.
		</p>

		<p class="t-6 fs90">
			It is advised not to store funds in a "DeFi Optimized" wallet for extended periods. This wallet type is best suited for immediate coin swaps using DeFi protocols, prioritizing speed and
			cost-efficiency over long-term security.
		</p>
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

	:global(.wiz_cc_dd) {
		top: 0;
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
			max-width: 410px;
		}
		.wiz_t_estimate_tbl td + td {
			max-width: 180px;
		}
	}

	@media (max-width: 991px) {
		.wiz_t_estimate_tbl_wrp {
			width: 100%;
			max-width: 90%;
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
