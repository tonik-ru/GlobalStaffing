<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, ToggleButton, Input, Dropdown, SectionReveal, Steps, Step, Tip, Button, ToggleSwitch, Label, Toggle } from '$lib/services/elements';
	import Data from '$lib/services/utilities/data';
	import { FormatString } from '$lib/services/utilities/format';
	import { isSafe, device } from '$lib/services/utilities/general';
	import { PaymentsInterface } from './services';
	import { eDestinationTypes } from '$lib/services/misc/types';
	import Note from '$lib/components/elements/Note.svelte';
	import RouteSettings from './Components/RouteSettings.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import ActivityLoader from '$components/loaders/ActivityLoader.svelte';
	import HoverMenu from '$elements/HoverMenu.svelte';

	onMount(async () => {});

	onDestroy(async () => {});

	let estimateTmr: NodeJS.Timeout;
	const estimateHandleInput = async () => {
		clearTimeout(estimateTmr);
		estimateTmr = setTimeout(async () => {
			await $PaymentsInterface.estimateAmount(true, false);
		}, 700);
	}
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


<div class="d-flex flex-column w100">
	{#if $PaymentsInterface.ui.settings.isInvoice}
		<span class="text-center db fs90 mt-2 mb-3 text-muted">The invoice features an automatically calculated total that cannot be modified.</span>
	{/if}

	<div class="d-flex flex-row gap-1 ai-s jc-s mb-1">

		<div class="d-flex flex-column gap-0 text-muted">
			<span class="fs95 t-6 lh-sm" style="margin-bottom:1px;">Amount {$PaymentsInterface.transaction.direction === 1 ? 'Sending' : 'Received'}</span>
			<span class="fs90 text-default t-5 lh-md">{$PaymentsInterface.transaction.direction === 1 ? 'Amount Received = Amount Entered - Fee' : 'Amount Received = Amount Entered'}</span>
		</div>

		<div class="ms-auto">
			<HoverMenu
				click={true}

				triggerClass=" ms-auto"
				items={[
					{text: 'Deduct Fee from Withdrawal Amount', value: 1},
					{text: 'Received amount will equal your entered amount', value: 2}
				]}
				bind:selectedValue={$PaymentsInterface.transaction.direction}
			>
				<svelte:fragment slot="trigger">
					<Button icon="pencil-square-o" iconSize={10}  size={30} kind="default" className="round nft_c_btn fs95 lh-1" text="Fee Deduction Mode" />
				</svelte:fragment>
			</HoverMenu>
		</div>
	</div>



	<div class="d-flex flex-row gap-0">
		<Input
		id="wiz_amount"
		type="text"
		inputmode="decimal"
		required="silent"
		size="xl"
		disabled={$PaymentsInterface.ui.settings.isInvoice}
		placeholder="Amount {$PaymentsInterface.transaction.coinCurrency.coinCode}"
		nativeAutocomplete={false}
		componentClass="t-6 fs120 btr0 bbr0"
		bind:valueUnmasked={$PaymentsInterface.transaction.fromAmount}
		on:enterKey={() => $PaymentsInterface.estimateAmountWithLoader()}
		format={$PaymentsInterface.ui.settings.amountFormat}
			onInput={() => {$PaymentsInterface.clearPrefill(); estimateHandleInput()}}
		/>
	

	{#if $PaymentsInterface.ui.settings.availableAssets.length > 1}
		<Dropdown
			coins
			minimal={$device.mobile}
			disabled={$PaymentsInterface.ui.settings.isInvoice}
			className="w30 wiz_cc_dd"
			elementClass="btl0 bbl0 bl-0"
			size="xl"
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
	<div class="col-12 mt-2">
		<div class="d-flex flex-row gap-1 ai-c jc-c">
			<Toggle text="25%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 25% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(25)} />
			<Toggle text="50%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 50% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(50)} />
			<Toggle text="75%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 75% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(75)} />
			<Toggle text="100%" size="xs" kind="pill" className="btn-default wire" data-tip="Prefill 100% of source wallet balance" onClick={async () => $PaymentsInterface.prefillAmount(100)} />
		</div>
	</div>
</div>

