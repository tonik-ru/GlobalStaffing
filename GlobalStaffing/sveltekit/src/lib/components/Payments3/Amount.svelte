<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { FormatString, number } from '$lib/services/utilities/format';
	import { device } from '$lib/services/utilities/general';
	import { PaymentsStore, PaymentsUIMicroStore, Payments } from './services';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import Input from '$elements/Input.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import Toggle from '$elements/Toggle.svelte';
	import ToggleButton from '$components/elements/ToggleButton.svelte';

	const PaymentsService = new Payments();

	onMount(async () => {});

	onDestroy(async () => {});

	let estimateTmr: NodeJS.Timeout;
	let prevAmount: number | null = null;
	const estimateHandleInput = async (timeout = 700) => {
		clearTimeout(estimateTmr);
		if ($PaymentsStore.estimate) {
			if (prevAmount && $PaymentsStore.transaction.fromAmount !== prevAmount) {
				$PaymentsStore.estimate.estimateID = '';
				$PaymentsStore.ui.settings.allowCreateTransaction = false;
			}
		}
		estimateTmr = setTimeout(async () => {
			if (!$PaymentsStore.transaction.fromAmount || $PaymentsStore.transaction.fromAmount <= 0) return;
			if (maxSource && $PaymentsStore.transaction.fromAmount > maxSource) return;
			// if (prevAmount && $PaymentsStore.transaction.fromAmount === prevAmount) return;
			// console.log('estimateHandleInput 4');
			await PaymentsService.estimateAmount({ initial: true, allowEmpty: false });
			prevAmount = structuredClone($PaymentsStore.transaction.fromAmount);
			setTimeout(async () => {
				prevAmount = null;
			}, 2000);
		}, timeout);
	};

	$: maxSource = $PaymentsStore.ui.settings.balanceConvertedToWorkingCoin
		? number($PaymentsStore.ui.settings.balanceConvertedToWorkingCoin)
		: ($PaymentsStore.transaction._fromAccount?.balanceFiat ?? undefined);

	$: availableBalance = $PaymentsStore.ui.settings.balanceConvertedToWorkingCoin
		? FormatString.Currency($PaymentsStore.ui.settings.balanceConvertedToWorkingCoin, { forceCrypto: true, currency: $PaymentsStore.transaction.coinCurrency.coinCode })
		: $PaymentsStore.transaction._fromAccount.coins?.[0]?.balanceFiat
			? `${FormatString.Currency($PaymentsStore.transaction._fromAccount.coins?.[0]?.balanceFiat, { forceCrypto: true, currency: $PaymentsStore.transaction.coinCurrency.coinCode })}`
			: '';

	$: feeDeductionModeText = $PaymentsStore.ui.wizardStepsBar.transfer[$PaymentsStore.transaction.direction - 1]?.text || '';
</script>

<div class="flex w-full! flex-col" class:disabled={!$PaymentsStore.ui.settings.allowEstimate}>
	<div class="mb-1 flex flex-row items-start justify-start gap-1">
		{#if $device.desktop}
			<div class="text-muted ns flex flex-col gap-0">
				<span class="fs95 t-6 lh-sm" style="margin-bottom:0px;">Amount <span class="text-danger">*</span></span>
			</div>
			<div class="ms-auto mb-1">
				<ToggleSwitch
					size="sm"
					disabled={!$PaymentsStore.ui.settings.enableModifyDirection}
					label="Receive Exact Amount"
					className="fs110 t-5"
					on:check={() => ($PaymentsStore.transaction.direction = 2)}
					on:uncheck={() => ($PaymentsStore.transaction.direction = 1)}
					on:change={() => PaymentsService.changeDirection({ clearAmount: true })}
				/>
			</div>
		{:else}
			<div class="mw100 mt-3 mb-4 flex flex-col items-center justify-center gap-1">
				<ToggleButton
					nav
					className="AlignCenter"
					iconPosition="left"
					iconSize={18}
					disabled={!$PaymentsStore.ui.settings.enableModifyDirection}
					items={$PaymentsStore.ui.wizardStepsBar.transfer}
					bind:selectedValue={$PaymentsStore.transaction.direction}
					on:select={() => PaymentsService.changeDirection({ clearAmount: true })}
				/>
				<span class="fs90 t-6 lh-sm mt-3">Fee Deduction Mode: {feeDeductionModeText}</span>
				<span class="fs80 t-4 lh-1">{$PaymentsStore.transaction.direction === 1 ? 'Amount Entered - Fee = Amount Received' : 'Amount Entered = Amount Received'}</span>
			</div>
		{/if}
	</div>

	{#if !$device.desktop}
		{#if $PaymentsStore.ui.settings.availableAssets.length > 1 && $PaymentsStore.transaction.direction === 1}
			<Dropdown
				coins
				className="mx-auto wa b-0  items-center justify-center"
				elementClass="b-0 mob_wiz_cc_dd"
				size="xs"
				items={$PaymentsStore.ui.settings.availableAssets}
				bind:selectedValue={$PaymentsStore.transaction.coinCurrency.coinCode}
				bind:selectedValue2={$PaymentsStore.transaction.coinCurrency.network}
				on:select={() => {
					PaymentsService.changeCoinCurrency({ clearAmount: true });
					document.getElementById('wiz_amount')?.focus();
				}}
			/>
		{/if}

		<span class="fs90 t-4 mt-2 mb-1 flex flex-row items-center justify-center gap-1">
			{#if availableBalance}
				{#if $PaymentsUIMicroStore.changeDirectionLoading}
					<ContentLoader width="80px" height="15px" />
				{:else}
					<span class="t-6 lh-1" style="user-select:all;">{availableBalance}</span>
					<span class=" lh-1 t-5">Available</span>
				{/if}
			{/if}
		</span>
	{/if}

	<div class="mb-3 flex flex-row gap-0 md:mb-0">
		<Input
			id="wiz_amount"
			type="text"
			inputmode="decimal"
			max={maxSource}
			required="silent"
			size="xl"
			disabled={!$PaymentsStore.ui.settings.allowEstimate}
			placeholder="Amount {$PaymentsStore.transaction.coinCurrency.coinCode}"
			nativeAutocomplete={false}
			componentClass="t-6 fs120 {$device.desktop ? 'btr0 bbr0' : ''} mob_wiz_amount"
			bind:valueUnmasked={$PaymentsStore.transaction.fromAmount}
			on:enterKey={() => {
				PaymentsService.clearPrefill();
				estimateHandleInput(0);
			}}
			format={$PaymentsStore.ui.settings.amountFormat}
			onInput={() => {
				console.log('onInput');
				PaymentsService.clearPrefill();
				estimateHandleInput();
			}}
		/>

		{#if $device.desktop}
			{#if $PaymentsStore.ui.settings.availableAssets.length > 1 && $PaymentsStore.transaction.direction === 1}
				<Dropdown
					coins
					className="w30 wiz_cc_dd"
					elementClass="btl0 bbl0 bl-0"
					dropdownMinWidth={50}
					size="xl"
					items={$PaymentsStore.ui.settings.availableAssets}
					bind:selectedValue={$PaymentsStore.transaction.coinCurrency.coinCode}
					bind:selectedValue2={$PaymentsStore.transaction.coinCurrency.network}
					on:select={() => {
						PaymentsService.changeCoinCurrency({ clearAmount: true });
						document.getElementById('wiz_amount')?.focus();
					}}
				/>
			{/if}
		{/if}
	</div>
	<div class="relative mt-2 flex flex-row items-center justify-center gap-1">
		{#if $device.desktop}
			<span class="fs90 t-4 absolute flex flex-col" style="left:0; top:-2px;">
				{#if availableBalance}
					<span class="fs80 text-muted">Max Available Amount To Send</span>

					{#if $PaymentsUIMicroStore.changeDirectionLoading}
						<ContentLoader width="80px" height="15px" />
					{:else}
						<span class="t-6 lh-sm" style="user-select:all;">≈{availableBalance}</span>
					{/if}
				{/if}
			</span>
		{/if}
		{#if $PaymentsStore.transaction.direction === 1 && $PaymentsStore.transaction.coinCurrency.coinCode === $PaymentsStore.transaction.fromCoin.coinCode}
			<div class="ms-auto flex flex-row items-center justify-center gap-1 xl:mx-auto">
				<Toggle
					text="25%"
					size={$device.desktop ? 'xs' : 'xs'}
					kind="pill"
					className="btn-default wire"
					data-tip="Prefill 25% of source wallet balance"
					onClick={async () => PaymentsService.prefillAmount(25)}
				/>
				<Toggle
					text="50%"
					size={$device.desktop ? 'xs' : 'xs'}
					kind="pill"
					className="btn-default wire"
					data-tip="Prefill 50% of source wallet balance"
					onClick={async () => PaymentsService.prefillAmount(50)}
				/>
				<Toggle
					text="75%"
					size={$device.desktop ? 'xs' : 'xs'}
					kind="pill"
					className="btn-default wire"
					data-tip="Prefill 75% of source wallet balance"
					onClick={async () => PaymentsService.prefillAmount(75)}
				/>
				<Toggle
					text="100%"
					size={$device.desktop ? 'xs' : 'xs'}
					kind="pill"
					className="btn-default wire"
					data-tip="Prefill 100% of source wallet balance"
					onClick={async () => PaymentsService.prefillAmount(100)}
				/>
			</div>
		{:else}
			<div class="mx-auto flex flex-row items-center justify-center gap-1" style:height="30px"></div>
		{/if}
	</div>
</div>

<style>
	@media (max-width: 992px) {
		:global(.mob_wiz_cc_dd) {
			background: var(--bg-default) !important;
			border-radius: 50px !important;
		}
		:global(body .mob_wiz_amount) {
			height: 80px !important;
			text-align: center !important;
			margin-top: 20px !important;
			font-size: 33px !important;
		}
	}
</style>
