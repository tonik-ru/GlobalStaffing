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

	let estimateTmr: NodeJS.Timeout;
	const estimateHandleInput = async () => {
		clearTimeout(estimateTmr);
		estimateTmr = setTimeout(async () => {
			await $PaymentsInterface.estimateAmount(true, false);
		}, 1000);
	}
</script>


	
	<div class="d-flex flex-column gap-3  ai-c">

	{#if $PaymentsInterface?.transaction?.fromCoin?.coinCode && $PaymentsInterface?.transaction?._fromAccount?.balanceFiat}
		<div class="w100 d-flex flex-row mb-0 ai-c jc-c  gap-2">

			<div class="d-flex flex-column jc-c ai-c" data-tip={$PaymentsInterface.transaction._fromAccount.displayNameDashboard}>
				<Label text="Available in {$PaymentsInterface.transaction._fromAccount.displayNameShort}" className="p-0 m-0 text-truncate" />

				<div class="d-flex flex-column ai-c jc-c mt-1">

					<!-- <span class="fs90 lh-sm t-6 d-block w-100 text-truncate" data-tip={$PaymentsInterface.transaction._fromAccount.displayNameDashboard}>{$PaymentsInterface.transaction._fromAccount.displayNameShort}</span>
				 -->
					<span class="fs110 lh-1 t-6 d-block w-100 text-truncate text-center">
						{FormatString.Currency($PaymentsInterface.transaction._fromAccount.balanceFiat)}
						{#if $PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin}
							<span class="t-4 fs80">({$PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin})</span>
						{/if}
					</span>
				</div>
			</div>

			<!-- <div class="d-flex flex-column ai-s jc-s flex-1-truncate">
				<Label text="Source Wallet" className="p-0 m-0" />
				<span class="fs90 lh-sm t-6 d-block w-100 text-truncate" data-tip={$PaymentsInterface.transaction._fromAccount.displayNameDashboard}>{$PaymentsInterface.transaction._fromAccount.displayNameShort}</span>
			</div>
			<div class="d-flex flex-column ai-c jc-s flex-1-truncate">
				<Label text="Available Balance" className="p-0 m-0" />
				<span class="fs90 lh-sm t-6 d-block w-100 text-truncate text-center">
					{FormatString.Currency($PaymentsInterface.transaction._fromAccount.balanceFiat)}
					{#if $PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin}
						<span class="t-4 fs90">({$PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin})</span>
					{/if}
				</span>
			</div>
			<div class="d-flex flex-column ai-e jc-s flex-1-truncate">
				<Label text="Input Currency" className="p-0 m-0" />
				<span class="fs90 lh-sm t-6 d-block w-100 text-truncate text-end">{$PaymentsInterface.transaction.coinCurrency.coinCode}</span>
			</div> -->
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
				disabled={$PaymentsInterface.ui.settings.isInvoice}
				placeholder="Amount {$PaymentsInterface.transaction.coinCurrency.coinCode}"
				nativeAutocomplete={false}
				bind:valueUnmasked={$PaymentsInterface.transaction.fromAmount}
				on:enterKey={() => $PaymentsInterface.estimateAmountWithLoader()}
				format={$PaymentsInterface.ui.settings.amountFormat}
				onInput={() => {$PaymentsInterface.clearPrefill(); estimateHandleInput()}}
			/>
	
			{#if $PaymentsInterface.ui.settings.isInvoice}
				<span class="text-center db fs90 mt-2 mb-3 text-muted">The invoice features an automatically calculated total that cannot be modified.</span>
			{/if}
	
			{#if $PaymentsInterface.ui.settings.availableAssets.length > 1}
				<Dropdown
					coins
					minimal={$device.mobile}
					disabled={$PaymentsInterface.ui.settings.isInvoice}
					className="p-a wa wiz_cc_dd {$device.desktop ? 'zoom-09' : ''}"
					elementClass="ps-md-2"
					height={45}
					style="top:10px; right:10px;"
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
		{#if $PaymentsInterface.transaction.direction == 1}
		<div class="col-12 mb-1">
			<div class="d-flex flex-row gap-1 ai-c jc-c">
				<Toggle text="25%" size="xs" kind="pill" className="btn-default wire" onClick={async () => $PaymentsInterface.prefillAmount(25)} />
				<Toggle text="50%" size="xs" kind="pill" className="btn-default wire" onClick={async () => $PaymentsInterface.prefillAmount(50)} />
				<Toggle text="75%" size="xs" kind="pill" className="btn-default wire" onClick={async () => $PaymentsInterface.prefillAmount(75)} />
				<Toggle text="100%" size="xs" kind="pill" className="btn-default wire" onClick={async () => $PaymentsInterface.prefillAmount(100)} />
			</div>
		</div>
		{/if}
	</div>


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
