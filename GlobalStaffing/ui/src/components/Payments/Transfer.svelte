<script type="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ModalHandler, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';
	import AmountScreen from './AmountScreen.svelte';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
	{#if !$PaymentsInterface.ui.transactionSuccess}
		{#if $PaymentsInterface.ui.wizardStep == 1}
			<div class="col-12">
				<Dropdown
					size="xl"
					search
					required
					placeholder="Select Source"
					accounts={$PaymentsInterface.objects.fromAccounts}
					label="From"
					bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}
					on:select={() => payments.wizardAccounts(1)} />
			</div>
			<div class="col-12">
				<Dropdown
					size="xl"
					search
					required
					placeholder="Select Destination"
					accounts={$PaymentsInterface.objects.toAccounts}
					label="To"
					bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}
					on:select={() => payments.wizardAccounts(2)} />
			</div>
		{:else if $PaymentsInterface.ui.wizardStep == 2}
			<AmountScreen {PaymentsInterface} {payments} />
		{:else if $PaymentsInterface.ui.wizardStep == 3 && $PaymentsInterface.objects.transactionSettings.transferEstimate && $PaymentsInterface.objects.transactionSettings.fromAccount && $PaymentsInterface.objects.transactionSettings.toAccount}
			<div class="wiz_transfer_estimate_ft p0 mx-auto">
				<div class="d-flex flex-column gap-2 p-4">
					<span class="lh-1 fs90 t-6">Sending</span>
					<div class="d-flex flex-row gap-2">
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.coinCode} />
						<span class="fs110">{$PaymentsInterface.objects.transactionSettings.fromAccount.displayName}</span>
						<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
							<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmountFiatTotal)}</h6>
							<span class="fs100 t-6 lh-1">
								{FormatString.Currency(
									$PaymentsInterface.objects.transactionSettings.transferEstimate.fromAmount,
									$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinFrom.coinCode
								)}
							</span>
							<span class="fs85 t-i lh-1 mt-1">
								Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.fromFees)}
							</span>
						</div>
					</div>
				</div>
				<hr class="p0 m0" />
				<div class="d-flex flex-column gap-2 p-4">
					<span class="lh-1 fs90 t-6">Receiving</span>
					<div class="d-flex flex-row gap-2">
						<SvgIcon size={28} showCoinCode={false} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo.coinCode} />
						<span class="fs110">{$PaymentsInterface.objects.transactionSettings.toAccount.displayName}</span>
						<div class="d-flex flex-column ms-auto text-end p-r mt--3 nowrap">
							<h6 class="m0 p0">{FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toAmountFiatTotal)}</h6>
							<span class="fs100 t-6 lh-1">
								{FormatString.Currency(
									$PaymentsInterface.objects.transactionSettings.transferEstimate.toAmount,
									$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinTo.coinCode
								)}
							</span>
							<span class="fs85 t-i lh-1 mt-1">
								Fee: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.transferEstimate.toFees)}
							</span>
						</div>
					</div>
				</div>
			</div>
			<div class="wfc minW60 mx-auto mt-4">
				<table class="wiz_t_estimate_tbl w100">
					<tr>
						<td>Asset:</td>
						<td class="text-end">
							<SvgIcon className="ms-auto" size={18} coinCode={$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinCurrency.coinCode} />
						</td>
					</tr>
					<tr>
						<td>Network:</td>
						<td class="text-end">
							{$PaymentsInterface.objects.transactionSettings.transferEstimate.CoinCurrency.network}
						</td>
					</tr>
					<tr>
						<td>Transfer Speed:</td>
						<td class="text-end">
							{#if $PaymentsInterface.objects.transactionSettings.fromAccount.isBB && $PaymentsInterface.objects.transactionSettings.toAccount.isBB}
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
					{#if $PaymentsInterface.objects.transactionSettings.fromAccount.isBB && $PaymentsInterface.objects.transactionSettings.toAccount.isBB}
						<tr>
							<td style="vertical-align:middle">
								<SvgIcon size={14} icon="app/pay-bill" />BB Transfer: <Tip title="BB Transfer" text="Making a transfer between two BB powered wallets is fast and cheap." />
							</td>
							<td class="text-end">
								<SvgIcon size={18} icon="check-circle-green" />
							</td>
						</tr>
					{/if}
				</table>
			</div>
		{/if}
	{:else}
		<div class="col-12">
			<SvgIcon icon="animated-success" size={80} className="AlignCenter" />
		</div>
	{/if}
</div>

<style>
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

	.wiz_t_estimate_tbl td {
		padding: 3px;
	}
</style>
