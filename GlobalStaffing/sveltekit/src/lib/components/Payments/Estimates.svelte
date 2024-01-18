<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ToggleSwitch, Label, Note, Image } from '$lib/services/elements';
	import { eDestinationTypes, eProfileSegments, eExchangeProviderType } from '$lib/services/misc/types';
	import { FormatString } from '$lib/services/utilities/format';
	import { PaymentsInterface, type Payments, SpritzApp } from './services';

	export let payments: Payments;

	$: isBankWithdraw =
		$PaymentsInterface.profile.data?.type == eDestinationTypes.Withdraw ||
		$PaymentsInterface.profile.data?.type == eDestinationTypes.Wire ||
		($PaymentsInterface.profile.data?.type == eDestinationTypes.Exchange && $PaymentsInterface.profile.data?.segment == eProfileSegments.Bank);

	// $: isWalletToWallet = $PaymentsInterface.profile.data?.type == eDestinationTypes.Wallet || $PaymentsInterface.profile.data.id <= 0 || $PaymentsInterface.profile.data.id === undefined;

	onMount(async () => {
		convertSlippageToAmount($PaymentsInterface.transactionInput.allowedSlippage, $PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiat);
	});

	onDestroy(async () => {});

	let convertedSlippageToAmount = 0;
	const convertSlippageToAmount = (slippage, amount) => {
		return (convertedSlippageToAmount = amount * (slippage / 100));
	};

	let hscTmr;
	const handleSlippageChange = async () => {
		clearTimeout(hscTmr);
		hscTmr = setTimeout(async () => {
			await payments.estimateAmount(true);
			convertSlippageToAmount($PaymentsInterface.transactionInput.allowedSlippage, $PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmountFiat);
		}, 500);
	};
</script>

{#if $PaymentsInterface.objects.transactionSettings?.transferEstimate}
	<div class="wiz_transfer_estimate_ft p0 mx-auto">
		<div class="d-flex flex-column gap-2 p-4">
			<!-- SENDING -->
			<span class="lh-1 fs90 t-6">Sending</span>
			<div class="d-flex flex-row gap-2 ai-c">
				<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom?.coinCode} />
				<span class="d-flex flex-column lh-1">
					<span class="fs110 lh-sm wb-all">{$PaymentsInterface.objects.transactionSettings.fromAccount?.displayName}</span>
					<span class="fs80">Network: {$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom?.network}</span>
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
						Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromFees)}
					</span>
				</div>
			</div>
		</div>
		<hr class="p0 m0" />
		<div class="d-flex flex-column gap-2 p-4">
			<!-- RECEIVING -->
			<span class="lh-1 fs90 t-6">Receiving</span>
			<div class="d-flex flex-row gap-2 ai-c">
				{#if $PaymentsInterface.ui.wizardType == 0}
					<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode} />
					<span class="d-flex flex-column lh-1">
						<span class="fs110 lh-sm wb-all">{$PaymentsInterface.objects.transactionSettings.toAccount?.displayName}</span>
						<span class="fs80">Network: {$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.network}</span>
					</span>
					<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
						<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiatTotal)}</h6>
						<span class="fs100 t-6 lh-1">
							{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmount, {
								currency: $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode,
								forceCrypto: true
							})}
						</span>
						<span class="fs85 t-i lh-1 mt-1">
							Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toFees)}
						</span>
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
						<span class="fs85 t-i lh-1 mt-1">
							Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toFees)}
						</span>
					</div>
				{/if}
			</div>
		</div>
	</div>

	{#if $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo?.coinCode === 'XRP' && $PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.coinCode === 'XRP'}
		<div class="wiz_transfer_estimate_ft_nb p0 mx-auto">
			<Note title="Incompatible Route" text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer." kind="danger" />
		</div>
	{/if}

	<div class="wfc minW60 mminW80 mx-auto mt-4">
		<table class="wiz_t_estimate_tbl w100">
			{#if !$PaymentsInterface.objects.exchangeTypes.directRoute && $PaymentsInterface.objects.exchangeTypes.exchangeTypes.length}
				<tr>
					<td>Exchange Type:</td>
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
						<td>Allowed Slippage:</td>
						<td class="ps-3">
							<Input size="sm" inputmode="decimal" required bind:valueUnmasked={$PaymentsInterface.transactionInput.allowedSlippage} format="%" max={100} on:maskUpdated={handleSlippageChange} />
						</td>
					</tr>
					<tr>
						<td />
						<td class="ps-3 text-end t-6 fs90">
							Allowed Slippage: {FormatString.Currency(convertedSlippageToAmount)}
						</td>
					</tr>
				{/if}
				{#if $PaymentsInterface.transactionInput.exchangeProviderType === eExchangeProviderType.UserExchange && $PaymentsInterface.objects.exchangeTypes.exchangeProviders.length}
					<tr>
						<td>Exchange User App:</td>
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
						<td>Wire Note:</td>
						<td class="text-end">
							<Input componentClass="line text-end" placeholder="Add your note..." size="sm" bind:value={$PaymentsInterface.transactionInput.wireNote} />
						</td>
					</tr>
				{/if}
				<tr>
					<td>Transfer Speed:</td>
					<td class="text-end">
						{#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.objects.transactionSettings.fromAccount?.isBB && $PaymentsInterface.objects.transactionSettings.toAccount?.isBB}
							Instant
						{:else if $PaymentsInterface.transactionInput.speed == 3}
							Fast
						{:else if $PaymentsInterface.transactionInput.speed == 10}
							<SvgIcon icon="fire" size={18} /> Immediate
						{/if}
					</td>
				</tr>
				{#if $PaymentsInterface.transactionInput.gurantee}
					<tr>
						<td>Guarantee Rate:</td>
						<td class="text-end">
							<SvgIcon size={18} icon="check-circle-green" />
						</td>
					</tr>
				{/if}
				{#if $PaymentsInterface.ui.wizardType == 0 && $PaymentsInterface.objects.transactionSettings.fromAccount?.isBB && $PaymentsInterface.objects.transactionSettings.toAccount?.isBB}
					<tr>
						<td style="vertical-align:middle">
							<SvgIcon size={14} icon="app/pay-bill" />BB Transfer: <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." />
						</td>
						<td class="text-end">
							<SvgIcon size={18} icon="check-circle-green" />
						</td>
					</tr>
				{/if}
			{/if}
		</table>
	</div>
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
		max-width: 90%;
	}

	.wiz_transfer_estimate_ft_nb {
		width: 100%;
		max-width: 90%;
	}

	.wiz_t_estimate_tbl td {
		padding: 3px;
	}
</style>
