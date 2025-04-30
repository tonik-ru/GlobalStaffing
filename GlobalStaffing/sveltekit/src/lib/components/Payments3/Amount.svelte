<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import Data from '$lib/services/utilities/data';
	import { FormatString, number } from '$lib/services/utilities/format';
	import { isSafe, device } from '$lib/services/utilities/general';
	import { PaymentsInterface } from './services';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import Note from '$lib/components/elements/Note.svelte';
	import RouteSettings from './Components/RouteSettings.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import HoverMenu from '$elements/HoverMenu.svelte';
	import Input from '$elements/Input.svelte';
	import Dropdown from '$elements/Dropdown.svelte';
	import ToggleSwitch from '$elements/ToggleSwitch.svelte';
	import Toggle from '$elements/Toggle.svelte';
	import { PaymentsUIMicro } from './services';

	onMount(async () => {});

	onDestroy(async () => {});

	let estimateTmr: NodeJS.Timeout;
	const estimateHandleInput = async (timeout = 700) => {
		if ($PaymentsInterface.estimate) {
			$PaymentsInterface.ui.settings.allowCreateTransaction = false;
		}
		clearTimeout(estimateTmr);
		estimateTmr = setTimeout(async () => {
			if (!$PaymentsInterface.transaction.fromAmount) return;
			if (maxSource && $PaymentsInterface.transaction.fromAmount > maxSource) return;
			await $PaymentsInterface.estimateAmount({ initial: true, allowEmpty: false });
		}, timeout);
	};

	$: maxSource = $PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin
		? number($PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin)
		: ($PaymentsInterface.transaction._fromAccount?.balanceFiat ?? undefined);

	$: availableBalance =
		$PaymentsInterface.ui.settings.balanceConvertedToWorkingCoin ||
		($PaymentsInterface.transaction._fromAccount.coins?.[0]?.balanceFiat ? `${$PaymentsInterface.transaction._fromAccount.coins?.[0]?.balanceFiat}` : '');
</script>

<!-- <div class="d-flex flex-column gap-2 w100">
    <Label text="Fee Deduction Mode" className="fs90 t-6 lh-sm m-0 p-0"  />
    
    <ToggleButton
        disabled={!$PaymentsInterface.ui.settings.enableModifyDirection}
        items={$PaymentsInterface.ui.wizardStepsBar.transfer}
		size="sm"
        bind:selectedValue={$PaymentsInterface.transaction.direction}
        on:select={() => $PaymentsInterface.changeDirection(true)}
    />
</div> -->

<div class="d-flex flex-column w100" class:disabled={!$PaymentsInterface.ui.settings.allowEstimate}>
	<!-- {#if $PaymentsInterface.ui.settings.isInvoice}
		<span class="text-center db fs90 mt-2 mb-3 text-muted">The invoice features an automatically calculated total that cannot be modified.</span>
	{/if} -->

	<div class="d-flex flex-row gap-1 ai-s jc-s mb-1">
		{#if $device.desktop}
			<div class="d-flex flex-column gap-0 text-muted">
				<span class="fs95 t-6 lh-sm" style="margin-bottom:0px;">Amount <span class="text-danger">*</span></span>
				<!-- <span class="fs85 text-muted t-5 lh-sm mb-1">{$PaymentsInterface.transaction.direction === 1 ? 'Amount Received = Amount Entered - Fee' : 'Amount Received = Amount Entered'}</span> -->
			</div>
		{/if}

		<div class="ms-auto">
			<ToggleSwitch
				size="sm"
				disabled={!$PaymentsInterface.ui.settings.enableModifyDirection}
				label="Receive Exact Amount"
				className="fs110 t-5"
				on:check={() => ($PaymentsInterface.transaction.direction = 2)}
				on:uncheck={() => ($PaymentsInterface.transaction.direction = 1)}
				on:change={() => $PaymentsInterface.changeDirection({ clearAmount: true })}
			/>
			<!-- <HoverMenu
				click={true}

				triggerClass=" ms-auto"
				items={[
					{text: 'Deduct Fee from sending amount', value: 1},
					{text: 'Received amount will equal your entered amount', value: 2}
				]}
				bind:selectedValue={$PaymentsInterface.transaction.direction}
			>
				<svelte:fragment slot="trigger">
					<Button icon="pencil-square-o" iconSize={10}  size={30} kind="default" className="round nft_c_btn fs95 lh-1" text="Fee Deduction Mode" />
				</svelte:fragment>
			</HoverMenu> -->
		</div>
	</div>

	<div class="d-flex flex-row gap-0">
		<Input
			id="wiz_amount"
			type="text"
			inputmode="decimal"
			max={maxSource}
			required="silent"
			size="xl"
			disabled={!$PaymentsInterface.ui.settings.allowEstimate}
			placeholder="Amount {$PaymentsInterface.transaction.coinCurrency.coinCode}"
			nativeAutocomplete={false}
			componentClass="t-6 fs120 btr0 bbr0"
			bind:valueUnmasked={$PaymentsInterface.transaction.fromAmount}
			on:enterKey={() => {
				$PaymentsInterface.clearPrefill();
				estimateHandleInput(0);
			}}
			format={$PaymentsInterface.ui.settings.amountFormat}
			onInput={() => {
				$PaymentsInterface.clearPrefill();
				estimateHandleInput();
			}}
		/>

		{#if $PaymentsInterface.ui.settings.availableAssets.length > 1}
			<Dropdown
				coins
				minimal={$device.mobile}
				className="w30 wiz_cc_dd"
				elementClass="btl0 bbl0 bl-0"
				dropdownMinWidth={50}
				size="xl"
				items={$PaymentsInterface.ui.settings.availableAssets}
				bind:selectedValue={$PaymentsInterface.transaction.coinCurrency.coinCode}
				bind:selectedValue2={$PaymentsInterface.transaction.coinCurrency.network}
				on:select={() => {
					$PaymentsInterface.changeCoinCurrency({ clearAmount: true });
					document.getElementById('wiz_amount')?.focus();
				}}
			/>
		{/if}
	</div>
	<div class="d-flex flex-row gap-1 mt-2 ai-c jc-c p-r">
		<span class="fs90 t-4 p-a d-flex flex-column" style="left:0; top:-2px;">
			{#if availableBalance}
				<span class="fs80 text-muted">Available {$PaymentsInterface.transaction.coinCurrency.coinCode}</span>

				{#if $PaymentsUIMicro.changeDirectionLoading}
					<ContentLoader width="80px" height="15px" />
				{:else}
					<span class="t-6 lh-sm" style="user-select:all;">{FormatString.Currency(availableBalance, { forceCrypto: true, currency: $PaymentsInterface.transaction.coinCurrency.coinCode })}</span>
				{/if}
			{/if}
		</span>
		{#if $PaymentsInterface.transaction.direction === 1 && $PaymentsInterface.transaction.coinCurrency.coinCode === $PaymentsInterface.transaction.fromCoin.coinCode}
			<div class="d-flex flex-row gap-1 ai-c jc-c {$device.desktop ? 'mx-auto' : 'ms-auto'}">
				<Toggle text="25%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 25% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(25)} />
				<Toggle text="50%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 50% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(50)} />
				<Toggle text="75%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 75% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(75)} />
				<Toggle text="100%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 100% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(100)} />
			</div>
		{:else}
			<div class="d-flex flex-row gap-1 ai-c jc-c mx-auto" style:height="30px"></div>
		{/if}
	</div>
</div>
