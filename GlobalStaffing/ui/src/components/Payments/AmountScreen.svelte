<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ToggleSwitch, Label, Toggle } from '../../services/elements';
	import Data from '../../services/utilities/data';
	import { FormatString } from '../../services/utilities/format';
	import { isSafe } from '../../services/utilities/general';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	onMount(async () => {});

	onDestroy(async () => {});
</script>

<div class="col-12">
	{#if $PaymentsInterface.objects.transactionSettings.fromAccount && $PaymentsInterface.objects.transactionSettings.fromAccount.coins[0]}
		<div class="w100 text-center mb-3">
			<h6>
				Available: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].balanceFiat)}
				{#if $PaymentsInterface.ui.balanceConvertedToWorkingCoin}
					<span class="t-4 fs90">({$PaymentsInterface.ui.balanceConvertedToWorkingCoin})</span>
				{/if}
				<!-- {#if !$PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].coinCode.startsWith('USD')}
					<span class="t-4 fs90"
						>({FormatString.Currency(
							$PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].balanceCoin,
							$PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].coinCode
						)})</span>
				{/if} -->
			</h6>
		</div>
	{/if}
	<div class="w100 p-r">
		<Input
			id="wiz_amount"
			type="text"
			required="silent"
			size="xxl"
			autofocus
			placeholder="Amount {$PaymentsInterface.transactionInput.coinCurrency.coinCode}"
			nativeAutocomplete={false}
			bind:valueUnmasked={$PaymentsInterface.transactionInput.amount}
			format={$PaymentsInterface.ui.amountFormat}
			onInput={() => payments.clearPrefill()} />

		{#if $PaymentsInterface.objects.availableAssets.length > 1}
			<Dropdown
				coins
				className="p-a wa wiz_cc_dd ghost"
				height={58}
				items={$PaymentsInterface.objects.availableAssets}
				bind:selectedValue={$PaymentsInterface.transactionInput.coinCurrency.coinCode}
				bind:selectedValue2={$PaymentsInterface.transactionInput.coinCurrency.network}
				on:select={() => {
					payments.changeCoinCurrency();
					document.getElementById('wiz_amount').focus();
				}} />
		{/if}
	</div>
</div>
{#if $PaymentsInterface.transactionInput.direction == 1}
	<div class="col-12 mb-1">
		<div class="d-flex flex-row gap-1 align-items-center justify-content-center">
			<Toggle text="25%" size="xs" kind="pill" onClick={() => payments.prefillAmount(25)} />
			<Toggle text="50%" size="xs" kind="pill" onClick={() => payments.prefillAmount(50)} />
			<Toggle text="75%" size="xs" kind="pill" onClick={() => payments.prefillAmount(75)} />
			{#if $PaymentsInterface.ui.allowDust}
				<Toggle text="100%" size="xs" kind="pill" onClick={() => payments.prefillAmount(-100)} />
			{:else}
				<Toggle text="100%" size="xs" kind="pill" onClick={() => payments.prefillAmount(100)} />
			{/if}
		</div>
	</div>
{/if}
{#if isSafe(() => $PaymentsInterface.profile.data.type) && $PaymentsInterface.profile.data.type != 5}
	<!-- 5 = BANK TRANSFER-->
	<div class="row mt-4">
		{#if isSafe(() => $PaymentsInterface.transactionInput.fromCoin.coinCode) && (!$PaymentsInterface.transactionInput.fromCoin.coinCode.startsWith('USD') || !$PaymentsInterface.transactionInput.toCoin.coinCode.startsWith('USD'))}
			<div class="col-6">
				<ToggleSwitch
					label="Guarantee Rate"
					bind:checked={$PaymentsInterface.transactionInput.gurantee}
					tip="System will guarantee conversion rate during fund exchange regardless of market conditions." />
			</div>
		{/if}
		{#if $PaymentsInterface.ui.wizardType == 1 || !$PaymentsInterface.objects.transactionSettings.fromAccount.isBB || !$PaymentsInterface.objects.transactionSettings.toAccount.isBB}
			<div class="col-6">
				<ToggleSwitch
					label="Immediate Transfer"
					on:check={() => ($PaymentsInterface.transactionInput.speed = 10)}
					on:uncheck={() => ($PaymentsInterface.transactionInput.speed = 3)}
					checked={$PaymentsInterface.transactionInput.speed == 10}
					tip="Immediate as fast as possible (under 2 min). Please note that a faster transaction will require a higher fee." />
			</div>
		{/if}
	</div>
{/if}
