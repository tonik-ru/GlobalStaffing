<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Dropdown, ToggleGroup, SvgIcon, Toggle, Label, Modal, Countdown, Button, ToggleButton } from '../../services/elements';
	import { FormatString } from './../../services/utilities/format';
	import QR from './../Invoices/QR.svelte';
	import { createEventDispatcher } from 'svelte';
	import fetch from '../../services/utilities/fetch';
	import { InvoicesInterface } from '../Invoices/services';

	export let open = false;
	export let title = 'Pay Invoice';
	export let text = '';
	export let invoice = [];
	export let coreInvoices = undefined;
	export let availableAssets = undefined;

	let networks = [];
	let expired = false;
	// console.log(data);

	if (invoice.length > 0) {
		title = 'Pay Invoice #' + invoice[0]['id'];
		// invoice = data['invoice'];
		// availableAssets = data['payment'];
	}

	const selectAsset = () => {
		let asset = $InvoicesInterface.objects.paymentMethod.coinCode;
		$InvoicesInterface.objects.depositInfo = undefined;
		$InvoicesInterface.objects.paymentMethod.network = '';
		for (let a of availableAssets) {
			if (asset == a.coinCode) {
				networks = a.currencies;
				break;
			}
		}
	};

	const generateDeposit = async () => {
		let asset = $InvoicesInterface.objects.paymentMethod.coinCode;
		let network = $InvoicesInterface.objects.paymentMethod.network;
		for (let a of availableAssets) {
			if (asset == a.coinCode) {
				for (let n of a.currencies) {
					if (n.network == network) {
						$InvoicesInterface.objects.depositInfo = n;
						await coreInvoices.sendSelectedPaymentMethod();
						break;
					}
				}
				break;
			}
		}
	};

	const dispatch = createEventDispatcher();
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{text}
		title=""
		width="600"
		allowTopClose={false}
		kind="full"
		closeButtonText="Close"
		hidePrimaryButton
		on:close={() => dispatch('close')}>
		<div slot="subtitle" class="mt-2 d-flex w100 flex-column">
			<div class="d-flex i-vc justify-content-between gap-1">
				<div class="d-flex i-vc justify-content-center gap-3">
					<SvgIcon icon="/app/bill-animated" size="xl" />
					<div>
						<h5>{title}</h5>
						<h6><span class="t-4">Invoice From:</span> {invoice[0].toCustomer.company}</h6>
						<h6><span class="t-4">Invoice Total:</span> {FormatString.Currency(invoice[0].totalValue)}</h6>
					</div>
				</div>

				<div class="d-flex align-items-end flex-column">
					{#if !expired}
						<h6 class="fs90">Pay within 15 minutes</h6>
					{:else}
						<h6 class="fs90">Payment window</h6>
					{/if}
					<Countdown className="invoiceTimer" countdown={900} circle={false} on:done={() => (expired = true)} />
				</div>
			</div>
			<div class="d-flex flex-wrap" />
		</div>

		{#if !expired}
			<Dropdown
				label="Paying Asset"
				required
				placeholder="Select Asset..."
				bind:selectedValue={$InvoicesInterface.objects.paymentMethod.coinCode}
				className="mb-3"
				items={availableAssets}
				itemsConstructor="text:coinCode,value:coinCode"
				on:select={() => selectAsset()} />

			{#if $InvoicesInterface.objects.paymentMethod.coinCode}
				<!-- <ToggleGroup label="Preffered Network" required group="payNetwork" className="mb-3">
                    {#each networks as n}
                        <Toggle
                            text={n['network']}
                            kind="pill"
                            size="sm"
                            checked={network == n['network']}
                            onClick={() => {
                                network = n['network'];
                                generateDeposit();
                            }} />
                    {/each}
                </ToggleGroup> -->

				<ToggleButton
					label="Preffered Network"
					items={networks}
					className="mb-4"
					itemsConstructor="text:networkName,value:network,sub:network"
					preselectItem
					maxShowItems={2}
					moreItemsText="Show More Networks"
					lessItemsText="Show Less Networks"
					bind:selectedValue={$InvoicesInterface.objects.paymentMethod.network}
					on:select={generateDeposit}
					ticket />
			{/if}
		{:else}
			<h6>Invoice Expired.</h6>
			{#if expired}
				<Button kind="default" text="Refresh" size="sm" onClick={() => location.reload()} />
			{/if}
		{/if}

		{#if !expired && $InvoicesInterface.objects.paymentMethod.coinCode != '' && $InvoicesInterface.objects.paymentMethod.network != '' && $InvoicesInterface.objects.depositInfo}
			<Label text="Payment Amount" />
			<h2 class="d-flex align-items-center gap-2 mb-3">
				{$InvoicesInterface.objects.depositInfo.amountFormatted}<span class="muted fs50 ns pa">{$InvoicesInterface.objects.paymentMethod.coinCode}</span>
				<Button icon="clipboard" size="sm" kind="default" clipboard={$InvoicesInterface.objects.depositInfo.amountFormatted} />
			</h2>
			<Label text="Payment Address" />
			<div class="d-flex gap-2 align-items-center mb-3 mt-3">
				<!-- <QR size="80" value="{depositInfo["depositAddress"]}?amount={depositInfo.amountFormatted}" title="Payment Address" text="Asset: <b>{depositInfo["coinCode"]}</b><br><div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {depositInfo["coinCode"]} to this wallet address!</div>"/> -->
				<QR
					size="90"
					value={$InvoicesInterface.objects.depositInfo['depositAddress']}
					title="Payment Address"
					text="Asset: <b>{$InvoicesInterface.objects.depositInfo['coinCode']}</b><br>Network: <b>{$InvoicesInterface.objects.depositInfo['network']}</b></b><br>
                        <div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {$InvoicesInterface.objects.depositInfo['coinCode']} ({$InvoicesInterface.objects.depositInfo[
						'network'
					]} network) to this wallet address!</div>" />
				<div class="d-flex gap-2 align-items-center">
					<span class="walletAddress t-6 fs100 nowrap lh-1">{$InvoicesInterface.objects.depositInfo['depositAddress']}</span>
					<Button icon="clipboard" size="sm" kind="default" clipboard={$InvoicesInterface.objects.depositInfo['depositAddress']} />
				</div>
			</div>
			<span class="db fs90 text-center alert alert-warning p5 b-r">
				<b>Transfer exact amount ({$InvoicesInterface.objects.depositInfo.amountFormatted}), otherwise transfer might get lost!</b>
				<br />
				Only transfer <b>{$InvoicesInterface.objects.depositInfo['coinCode']}</b> using <b>{$InvoicesInterface.objects.depositInfo['network']}</b> network to the address generated above!
				<br /><br />
				After payment is made, you can close this window.
			</span>
		{/if}
	</svelte:component>
{/if}

<style>
	:global(.invoiceTimer) {
		max-width: 180px;
	}
</style>
