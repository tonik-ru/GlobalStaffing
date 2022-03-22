<script type="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Toggle, ToggleSwitch, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ModalHandler, Label } from '../../services/elements';
	import { FormatString } from '../../services/utilities/format';

	export let PaymentsInterface: any = [];
	export let payments: any = [];

	let revealAdvanced = false;
</script>

<div id="wiz_transfer" class="row g-3">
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
		<div class="col-12">
			{#if $PaymentsInterface.objects.fromAccount && $PaymentsInterface.objects.fromAccount.coins[0]}
				<div class="w100 text-center mb-3">
					<h6>
						Available: {FormatString.Currency($PaymentsInterface.objects.fromAccount.coins[0].balanceFiat)}
						{#if !$PaymentsInterface.objects.fromAccount.coins[0].coinCode.startsWith('USD')}
							<span class="t-4 fs90"
								>({FormatString.Currency($PaymentsInterface.objects.fromAccount.coins[0].balanceCoin, $PaymentsInterface.objects.fromAccount.coins[0].coinCode)})</span>
						{/if}
					</h6>
				</div>
			{/if}
			<div class="w100 p-r">
				<Input
					id="wiz_amount"
					type="text"
					inputmode="decimal"
					required="silent"
					size="xxl"
					autofocus
					placeholder="Amount {$PaymentsInterface.transactionInput.coinCurrency.coinCode}"
					disableAutocomplete
					bind:valueUnmasked={$PaymentsInterface.transactionInput.amount}
					format={$PaymentsInterface.ui.amountFormat} />

				{#if $PaymentsInterface.objects.availableAssets.length > 1}
					<Dropdown
						className="p-a wa wiz_cc_dd ghost"
						height={58}
						items={$PaymentsInterface.objects.availableAssets}
						bind:selectedValue={$PaymentsInterface.transactionInput.coinCurrency.coinCode}
						bind:selectedValue2={$PaymentsInterface.transactionInput.coinCurrency.network}
						on:select={() => payments.changeCoinCurrency()} />
				{/if}
			</div>
		</div>
		{#if $PaymentsInterface.transactionInput.direction == 1}
			<div class="col-12 mb-1">
				<div class="d-flex flex-row gap-1 align-items-center justify-content-center">
					<Toggle text="25%" size="xs" kind="pill" onClick={() => payments.prefillAmount(25)} />
					<Toggle text="50%" size="xs" kind="pill" onClick={() => payments.prefillAmount(50)} />
					<Toggle text="75%" size="xs" kind="pill" onClick={() => payments.prefillAmount(75)} />
					<Toggle text="{$PaymentsInterface.ui.allowDust ? '~' : ''}100%" size="xs" kind="pill" onClick={() => payments.prefillAmount(100)} />
					{#if $PaymentsInterface.ui.allowDust}
						<Toggle text="DUST" size="xs" kind="pill" onClick={() => payments.prefillAmount(-100)} />
					{/if}
				</div>
			</div>
		{/if}
		<div class="row mt-4">
			<div class="col-6">
				<ToggleSwitch label="Guarantee Rate" tip="System will guarantee conversion rate during fund exchange regardless of market conditions." />
			</div>
			<div class="col-6">
				<ToggleSwitch label="Immediate Transfer" tip="Immediate	as fast as possible (under 2 min). Please note that a faster transaction will require a higher fee." />
			</div>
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
</style>
