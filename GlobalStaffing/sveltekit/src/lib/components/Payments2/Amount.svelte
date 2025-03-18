<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ToggleSwitch, Label, Toggle } from '$lib/services/elements';
	import Data from '$lib/services/utilities/data';
	import { FormatString } from '$lib/services/utilities/format';
	import { isSafe, device } from '$lib/services/utilities/general';
	import { PaymentsInterface } from './services';
	import { eDestinationTypes } from '$lib/services/misc/types';

	onMount(async () => {});

	onDestroy(async () => {});
</script>

<div class="col-12">
	<!-- {#if Array.isArray($PaymentsInterface?.objects?.transactionSettings?.fromAccount?.coins) && $PaymentsInterface.objects.transactionSettings.fromAccount.coins[0]}
		<div class="w100 text-center mb-3">
			<h6>
				Available: {FormatString.Currency($PaymentsInterface.objects.transactionSettings.fromAccount.coins[0].balanceFiat)}
				{#if $PaymentsInterface.ui.balanceConvertedToWorkingCoin}
					<span class="t-4 fs90">({$PaymentsInterface.ui.balanceConvertedToWorkingCoin})</span>
				{/if}
			</h6>
		</div>
	{/if} -->
	<div class="w100 p-r">
		<Input
			id="wiz_amount"
			type="text"
			inputmode="decimal"
			required="silent"
			size="xxl"
			autofocus
			disabled={$PaymentsInterface.ui.settings.isInvoice}
			placeholder="Amount {$PaymentsInterface.transaction.coinCurrency.coinCode}"
			nativeAutocomplete={false}
			bind:valueUnmasked={$PaymentsInterface.transaction.fromAmount}
			format={$PaymentsInterface.ui.settings.amountFormat}
			onInput={() => $PaymentsInterface.clearPrefill()}
		/>

		{#if $PaymentsInterface.ui.settings.isInvoice}
			<span class="text-center db fs90 mt-2 mb-3 text-muted">The invoice features an automatically calculated total that cannot be modified.</span>
		{/if}

		{#if $PaymentsInterface.ui.settings.availableAssets.length > 1}
			<Dropdown
				coins
				minimal={$device.mobile}
				disabled={$PaymentsInterface.ui.settings.isInvoice}
				className="p-a wa wiz_cc_dd"
				height={52}
				items={$PaymentsInterface.ui.settings.availableAssets}
				bind:selectedValue={$PaymentsInterface.transaction.coinCurrency.coinCode}
				bind:selectedValue2={$PaymentsInterface.transaction.coinCurrency.network}
				on:select={() => {
					$PaymentsInterface.changeCoinCurrency(true);
					document.getElementById('wiz_amount')?.focus();
				}}
			/>
		{/if}
	</div>
</div>
{#if $PaymentsInterface.transaction.direction == 1}
	<div class="col-12 mb-1">
		<div class="d-flex flex-row gap-1 ai-c jc-c">
			<Toggle text="25%" size="xs" kind="pill" onClick={async () => $PaymentsInterface.prefillAmount(25)} />
			<Toggle text="50%" size="xs" kind="pill" onClick={async () => $PaymentsInterface.prefillAmount(50)} />
			<Toggle text="75%" size="xs" kind="pill" onClick={async () => $PaymentsInterface.prefillAmount(75)} />
			<Toggle text="100%" size="xs" kind="pill" onClick={async () => $PaymentsInterface.prefillAmount(100)} />
		</div>
	</div>
{/if}

<!-- {#if $PaymentsInterface.profile?.data?.type !== eDestinationTypes.Wire}
	
	<div class="d-flex flex-row gap-3 ai-c">
		{#if !$PaymentsInterface.transactionInput?.fromCoin?.coinCode.startsWith('USD') || !$PaymentsInterface.transactionInput?.toCoin?.coinCode.startsWith('USD')}
			<div class="flex-1">
				<ToggleSwitch
					label="Guarantee Rate"
					bind:checked={$PaymentsInterface.transactionInput.gurantee}
					tip="System will guarantee conversion rate during fund exchange regardless of market conditions."
				/>
			</div>
		{/if}

		{#if !$PaymentsInterface.objects.transactionSettings.fromAccount.isBB}
			<div class="flex-1">
				<ToggleSwitch
					label="Immediate Transfer"
					on:check={() => ($PaymentsInterface.transactionInput.speed = 10)}
					on:uncheck={() => ($PaymentsInterface.transactionInput.speed = 3)}
					checked={$PaymentsInterface.transactionInput.speed == 10}
					tip="Immediate as fast as possible (under 2 min). Please note that a faster transaction will require a higher fee."
				/>
			</div>
		{/if}
	</div>
{/if} -->
