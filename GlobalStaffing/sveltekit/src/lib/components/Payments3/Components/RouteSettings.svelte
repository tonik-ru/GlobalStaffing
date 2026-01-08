<script context="module">
	import { PaymentsStore, Payments } from '../services';
	import { get } from 'svelte/store';
	import { device } from '$lib/services/utilities/general';

	export const convertSlippageToAmount = (slippage, amount) => {
		const $Payments = get(PaymentsStore);
		return ($Payments.transaction._convertedSlippageToAmount = amount * (slippage / 100));
	};
</script>

<script lang="ts">
	import { eDestinationTypes, eProfileSegments, eExchangeProviderType } from '$lib/services/misc/types';
	import { FormatString } from '$lib/services/utilities/format';
	import { eWizardType } from '../services';

	import Dropdown from '$elements/Dropdown.svelte';
	import Slider from '$elements/Slider.svelte';
	import Input from '$elements/Input.svelte';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import Tip from '$elements/Tip.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import Link from '$elements/Link.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import DefiTradingWalletInfoModal from '$components/Payments3/Components/DefiTradingWalletInfoModal.svelte';
	import Note from '$elements/Note.svelte';

	const PaymentsService = new Payments();

	let defiTradingWalletInfoModal = false;
	let hscTmr;
	let hscValue;
	const handleSlippageChange = async (instant = false) => {
		if ($PaymentsStore.transaction.allowedSlippage === hscValue) return;
		clearTimeout(hscTmr);
		hscTmr = setTimeout(
			async () => {
				await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false, userChangedSlippage: true });
				convertSlippageToAmount($PaymentsStore.transaction.allowedSlippage, $PaymentsStore.estimate?.fromAmountFiat);
				hscValue = $PaymentsStore.transaction.allowedSlippage;
			},
			instant ? 1 : 800
		);
	};

	let previousEstimate: tEstimateTransactionResult | undefined = undefined;
	$: if ($PaymentsStore.estimate && $PaymentsStore.estimate.estimateID) {
		previousEstimate = structuredClone($PaymentsStore.estimate);
	}

	$: isBankWithdraw =
		($PaymentsStore.transaction._profile?.type == eDestinationTypes.Exchange && $PaymentsStore.transaction._profile?.segment == eProfileSegments.Bank) ||
		($PaymentsStore.ui.settings.isSpritz && $PaymentsStore.transaction._profile?.type == eDestinationTypes.SpritzBank);

	$: dexImpact = $PaymentsStore.estimate ? (($PaymentsStore.estimate.lossAmountFiat + $PaymentsStore.estimate.fromFeesFiat) * 100) / $PaymentsStore.estimate.fromAmountFiatTotal : 0;
</script>

{#if ($PaymentsStore.ui.wizardType !== eWizardType.Invoices && $PaymentsStore.estimate && $PaymentsStore.estimate._key) || previousEstimate}
	{#if $PaymentsStore.estimate?.CoinTo?.coinCode === 'XRP' && $PaymentsStore.estimate?.CoinFrom?.coinCode === 'XRP'}
		<div class="wiz_transfer_estimate_ft_nb">
			<Note
				title="Incompatible Route"
				className="bg-white ss fs85"
				iconSize={14}
				text="Currently, we don't support transfers between XRP wallets. Please choose a different coin for the source of your transfer."
				kind="danger"
			/>
		</div>
	{:else}
		<div class="flex w-full! flex-col gap-2">
			<div class="flex w-full! flex-col gap-2 md:gap-1">
				{#if !$PaymentsStore.uiData.exchange.directRoute && $PaymentsStore.uiData.exchange.exchangeTypes.length && $PaymentsStore.ui.wizardType !== eWizardType.Invoices}
					<div class="routeSettingItem flex flex-row">
						<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Swapping Route</span>
						<Dropdown
							size={$device.desktop ? 'xs' : 'sm'}
							items={$PaymentsStore.uiData.exchange.exchangeTypes}
							itemsConstructor="text:Value,value:ID"
							itemSelectedKey="Selected"
							elementClass="fs90"
							required
							bind:selectedValue={$PaymentsStore.transaction.exchangeProviderType}
							on:select={async () => {
								await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false });
								convertSlippageToAmount;
							}}
						/>
					</div>
					{#if $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.Defi}
						<div class="routeSettingItem flex flex-row">
							<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Slippage Tolerance</span>
							<Slider
								bind:minValue={$PaymentsStore.transaction.allowedSlippage}
								min={0}
								max={10}
								inputMax={100}
								step={0.1}
								range={false}
								showInputOnly
								showInput
								shortCuts={[0.1, 0.5, 1, 3, 5]}
								className="w-full!"
								inputSize={$device.desktop ? 'xs' : 'sm'}
								inputSuffixSymbol="%"
								on:set={() => handleSlippageChange(true)}
							/>
						</div>
						<div class="routeSettingItem flex flex-row">
							<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Allowed Retries</span>
							<div class="flex w-full! flex-col gap-0">
								<Dropdown
									size={$device.desktop ? 'xs' : 'sm'}
									items={$PaymentsStore.uiData.allowedRetries}
									required
									elementClass="fs90"
									className=""
									bind:selectedValue={$PaymentsStore.transaction.allowedRetries}
									on:select={async () => {
										await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false });
										convertSlippageToAmount;
									}}
								/>

								{#if $PaymentsStore.transaction.allowedRetries > 1}
									<div class="mt-1 flex flex-col items-start">
										<span class="fs70 text-default db lh-md nowrap text-center"
											>* Each retry incurs an extra ≈<span class="t-6 text-default">{FormatString.Currency($PaymentsStore.estimate?.fromFeesFiat)}</span> fee</span
										>
										{#if $PaymentsStore.transaction.allowedRetries === 600}
											<span class="fs70 text-default db lh-sm nowrap text-center">** Retry will run for up to 5 hours</span>
										{/if}
									</div>
								{/if}
							</div>
						</div>
					{/if}
					{#if $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.UserExchange && $PaymentsStore.uiData.exchange.exchangeProviders.length}
						<div class="routeSettingItem flex flex-row">
							<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Exchange App</span>
							<Dropdown
								size={$device.desktop ? 'xs' : 'sm'}
								items={$PaymentsStore.uiData.exchange.exchangeProviders}
								itemsConstructor="text:Value,value:ID"
								itemSelectedKey="Selected"
								elementClass="fs90"
								required
								bind:selectedValue={$PaymentsStore.transaction.exchangeProviderAppID}
								on:select={() => PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false })}
							/>
						</div>
					{/if}

					{#if $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.Defi && $PaymentsStore.estimate?.lossAmountFiat}
						<div class="routeSettingItem flex flex-row">
							<span class="fs75 lh-1t-6 text-default routeSettingItemLabel relative flex items-center justify-start gap-1" style="margin-top:-7px;">
								<span class="t-6"> DEX Loss </span>
								<Tip
									size={12}
									title="DEX Loss"
									text="The DEX Loss is the amount of crypto that is lost in the exchange process. This is due to the fact that the exchange rate is not 1:1. The DEX Loss is calculated based on the current market price of the crypto you are exchanging."
								/>
							</span>

							<div class="flex w-full! flex-row items-center justify-start gap-6 pt-1">
								<span class="fs90 t-6">
									≈{FormatString.Currency($PaymentsStore.estimate?.lossAmountFiat)}
								</span>

								<span
									class="fs85 b-r lh-1 t-5 relative ms-auto flex gap-1"
									style="margin-top:-1px; padding:3px 4px; border:2px solid {dexImpact > 4 ? '#e01c1ca3' : dexImpact > 1 && dexImpact <= 4 ? '#ff9600b8' : 'transparent'};"
								>
									<span class="fs90 t-6 flex items-center justify-end gap-1">Impact:</span>

									<span>≈{Math.abs(dexImpact).toFixed(2)}% </span>
								</span>
							</div>
						</div>
					{/if}

					{#if !$PaymentsStore.transaction._fromAccount?.autoReplenish && (!$PaymentsStore.transaction._fromAccount?.isBB || ($PaymentsStore.transaction._fromAccount?.isBB && $PaymentsStore.transaction._toAccount?.isBB))}
						<div class="routeSettingItem flex flex-row">
							<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Transfer Speed</span>
							{#if $PaymentsStore.ui.wizardType == 0 && $PaymentsStore.transaction._fromAccount?.isBB && $PaymentsStore.transaction._toAccount?.isBB}
								<span class="lh-1 t-5 fs90 bba-primary flex items-center justify-start gap-1"><SvgIcon icon="bolt" size={14} /> Instant</span>
							{:else}
								<Dropdown
									size={$device.desktop ? 'xs' : 'sm'}
									elementClass="fs90"
									items={[
										{ text: 'Fast', value: 3 },
										{ text: 'Immediate', value: 10 }
									]}
									bind:selectedValue={$PaymentsStore.transaction.speed}
									on:select={() => PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false })}
								/>
							{/if}
						</div>
					{/if}
				{:else if $PaymentsStore.uiData.exchange.directRoute || (!$PaymentsStore.uiData.exchange.directRoute && $PaymentsStore.uiData.exchange.exchangeTypes.length)}
					<div class="routeSettingItem flex flex-row">
						<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2"
							>{$PaymentsStore.transaction.fromCoin.coinCode === $PaymentsStore.transaction.toCoin.coinCode ? 'Route' : 'Swapping Route'}</span
						>
						{#if $PaymentsStore.uiData?.exchange?.exchangeTypes?.length}
							<Dropdown
								size={$device.desktop ? 'xs' : 'sm'}
								items={$PaymentsStore.uiData.exchange.exchangeTypes}
								itemsConstructor="text:Value,value:ID"
								itemSelectedKey="Selected"
								elementClass="fs90"
								required
								bind:selectedValue={$PaymentsStore.transaction.exchangeProviderType}
								on:select={async () => {
									await PaymentsService.estimateAmountWithLoader({ updateStore: true, initial: false });
									convertSlippageToAmount;
								}}
							/>
						{:else if $PaymentsStore.uiData.exchange.directRoute}
							<span class="lh-1 t-5 fs90 flex items-center justify-start gap-1"><SvgIcon icon="check-circle-green" size={14} /> Instant Transfer</span>
						{/if}
					</div>
				{/if}
				{#if isBankWithdraw}
					<div class="routeSettingItem flex flex-row">
						<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Wire Note</span>
						<Input placeholder="Add note..." size={$device.desktop ? 'xs' : 'sm'} bind:value={$PaymentsStore.transaction._wireNote} />
					</div>
				{/if}

				{#if $PaymentsStore.transaction.gurantee}
					<div class="routeSettingItem flex flex-row">
						<span class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2">Guarantee Rate</span>
						<span class="lh-1 t-5 fs90 flex items-center justify-start gap-1"><SvgIcon icon="check-circle-green" size={14} /> Guaranteed</span>
					</div>
				{/if}
				{#if $PaymentsStore.transaction._profile && $PaymentsStore.transaction._profile.toCoinCode === 'XRP'}
					<div class="routeSettingItem flex flex-row">
						<span
							class="fs75 lh-1 db t-6 text-default routeSettingItemLabel mb-2"
							data-tip="Exchanges need a destination tag for transaction identification. If transferring to a ledger, it's not needed. Otherwise, it's required.">Destination Tag (MEMO)</span
						>
						<Input placeholder="" size={$device.desktop ? 'xs' : 'sm'} bind:value={$PaymentsStore.transaction._profile.destinationTransactionNote} />
					</div>
				{/if}
			</div>
		</div>
		{#if !$PaymentsStore.transaction._fromAccount?.autoReplenish && $PaymentsStore.transaction.speed === 10 && $PaymentsStore.transaction.exchangeProviderType === eExchangeProviderType.Defi && !$PaymentsStore.transaction._fromAccount?.isBB}
			<div class="fs90 bt-1 mt-4 flex flex-col gap-1 pt-4">
				<span class="flex items-start gap-1">
					<SvgIcon icon="warning-black" className=" text-warning" size={18} />
					<div class="flex flex-col">
						<span class="fs100 t-6 lh-1 mb-2"
							>Switching To Trading Wallet <Link
								className="inline-flex float-end fs90 t-4"
								kind="default"
								icon="info"
								size="xs"
								iconSize={10}
								text="More"
								onClick={() => (defiTradingWalletInfoModal = true)}
							/></span
						>
						<span class="fs90 lh-sm text-neutral mb-3">Selecting "Immediate" speed on DeFi converts your paying wallet into a DeFi optimized trading wallet. </span>

						<ToggleSwitch required className="fs90 t-6" label="I agree and wish to proceed" />
					</div>
				</span>
			</div>
		{/if}

		<!-- {#if !$PaymentsStore.uiData.exchange.directRoute && !$PaymentsStore.uiData.exchange.exchangeTypes.length}
			<div class="js-c flex items-center justify-center gap-2">
				<SvgIcon icon="warning-red" />
				<span class="t-6 fs110">Exchange provider is not available</span>
			</div>
		{/if} -->

		{#if defiTradingWalletInfoModal}
			<DefiTradingWalletInfoModal bind:open={defiTradingWalletInfoModal} />
		{/if}
	{/if}
{/if}

<style>
	@media (min-width: 992px) {
		.routeSettingItem {
			width: 100%;
			min-width: 50px;
		}

		.routeSettingItemLabel {
			width: 130px;
			padding-top: 1em;
			flex: 1;
			max-width: 130px;
			min-width: 130px;
		}
	}

	@media (max-width: 992px) {
		.routeSettingItem {
			width: 100%;
			align-items: center;
		}

		.routeSettingItemLabel {
			width: 100%;
			max-width: 40%;
			margin-bottom: 0 !important;
			margin-top: 0 !important;
		}

		.routeSettingItem > span + span {
			width: 100%;
		}
	}
</style>
