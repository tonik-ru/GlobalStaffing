<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import {
		Dropdown,
		SvgIcon,
		Label,
		Modal,
		Countdown,
		Button,
		ToggleButton
	} from '$lib/services/elements';
	import { FormatString } from '$lib/services/utilities/format';
	import QR from './../Invoices/QR.svelte';
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { InvoicesInterface } from '../Invoices/services';

	export let open = false;
	export let title = 'Pay Invoice';
	export let text = '';
	export let invoice: any = [];
	export let coreInvoices: any = undefined;
	export let availableAssets: iInvoiceCoin[] | undefined = undefined;

	const dispatch = createEventDispatcher();
	let networks: any = [];
	let expired = false;

	if (invoice.length > 0) {
		title = 'Pay Invoice #' + invoice[0]['id'];
	}

	const selectAsset = () => {
		let asset = $InvoicesInterface.objects.paymentMethod.coinCode;
		$InvoicesInterface.objects.depositInfo = undefined;
		$InvoicesInterface.objects.paymentMethod.network = '';
		if (availableAssets) {
			for (let a of availableAssets) {
				if (asset == a.coinCode) {
					networks = a.currencies;
					break;
				}
			}
		}
	};

	const generateDeposit = async () => {
		let asset = $InvoicesInterface.objects.paymentMethod.coinCode;
		let network = $InvoicesInterface.objects.paymentMethod.network;
		if (availableAssets) {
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
		}
	};

	let checkPaidStatusInterval: NodeJS.Timeout;
	onMount(async () => {
		let invoice = $InvoicesInterface.objects.loadedInvoice?.invoices[0];
		let publicID = invoice?.publicURL;
		if (publicID) {
			checkPaidStatusInterval = setInterval(async () => {
				if (invoice?.invoiceStatus != 1) {
					await coreInvoices.checkPaidStatus(publicID);
				} else {
					clearInterval(checkPaidStatusInterval);
				}
			}, 120000); // 2 minutes interval
		}

		if (document.visibilityState) {
			document.addEventListener('visibilitychange', handleVisibilityChange, false);
		}
	});

	const handleVisibilityChange = async () => {
		let invoice = $InvoicesInterface.objects.loadedInvoice?.invoices[0];
		if (document.visibilityState == 'visible') {
			let publicID = invoice?.publicURL;
			if (publicID && $InvoicesInterface.objects.depositInfo && invoice?.invoiceStatus != 1) {
				await coreInvoices.checkPaidStatus(publicID);
			} else if (invoice?.invoiceStatus == 1) {
				document.removeEventListener('visibilitychange', handleVisibilityChange);
			}
		}
	};

	onDestroy(() => {
		clearInterval(checkPaidStatusInterval);
		document.removeEventListener('visibilitychange', handleVisibilityChange);
	});
</script>

{#if open}
	<svelte:component
		this={Modal}
		bind:open
		{...$$restProps}
		{text}
		title=""
		width={600}
		kind="full"
		closeButtonText="Close"
		hidePrimaryButton
		on:close={() => dispatch('close')}
	>
		<div slot="subtitle" class="mt-2 d-flex w100 flex-column">
			<div class="d-flex ai-c jc-between gap-1">
				<div class="d-flex ai-c jc-c gap-3">
					<SvgIcon icon="/nopack/bill-animated" size="xl" />
					<div>
						<h5>{title}</h5>
						{#if invoice[0].toCustomer.company || invoice[0].toCustomer.name || invoice[0].toCustomer.email}
							<h6>
								<span class="t-4">Invoice From: </span>
								{#if invoice[0].toCustomer.company}
									{invoice[0].toCustomer.company}
								{:else if invoice[0].toCustomer.name}
									{invoice[0].toCustomer.name}
								{:else}
									{invoice[0].toCustomer.email}
								{/if}
							</h6>
						{/if}
						<h6>
							<span class="t-4">Invoice Total:</span>
							{FormatString.Currency(invoice[0].totalValue)}
						</h6>
					</div>
				</div>

				<div class="d-flex ai-e flex-column">
					{#if !expired}
						<h6 class="fs90">Pay within 15 minutes</h6>
					{:else}
						<h6 class="fs90">Payment window</h6>
					{/if}
					<Countdown
						className="invoiceTimer"
						countdown={900}
						circle={false}
						on:done={() => {
							expired = true;
						}}
					/>
				</div>
			</div>
			<div class="d-flex flex-wrap" />
		</div>

		{#if !expired && !$InvoicesInterface.states.invoicePaid}
			<Dropdown
				coins
				label="Paying Asset"
				required
				placeholder="Select Asset..."
				bind:selectedValue={$InvoicesInterface.objects.paymentMethod.coinCode}
				className="mb-3"
				items={availableAssets}
				itemsConstructor="text:coinCode,value:coinCode"
				itemAddonText="minPrice"
				addonTitle="Estimate from"
				on:select={() => selectAsset()}
			/>

			{#if $InvoicesInterface.objects.paymentMethod.coinCode}
				<ToggleButton
					label="Preferred Network"
					items={networks}
					className="mb-4"
					itemsConstructor="text:networkName,value:network,sub:network"
					preselectItem
					maxShowItems={2}
					moreItemsText="Show More Networks"
					lessItemsText="Show Less Networks"
					itemAddonText="amountFiatFormatted"
					addonTitle="Estimate Incl. Fees"
					bind:selectedValue={$InvoicesInterface.objects.paymentMethod.network}
					on:select={generateDeposit}
					ticket
				/>
			{/if}
		{:else}
			<div class="d-flex flex-column ai-c text-center">
				{#if $InvoicesInterface.states.invoicePaid}
					<SvgIcon icon="/nopack/animated-success" className="mb-3" size={75} />
					<h5>Invoice Paid Successfully</h5>
				{:else}
					<h6>Invoice Expired</h6>
					<p>
						Payment window expired. Please refresh the invoice if you would like to make a payment
						now.
					</p>
					<Button
						kind="primary round"
						text="Refresh"
						size="lg"
						onClick={async () => {
							await coreInvoices.closePayingInvoice();
							await coreInvoices.payInvoice();
						}}
					/>
				{/if}
			</div>
		{/if}

		{#if !expired && $InvoicesInterface.objects.paymentMethod.coinCode != '' && $InvoicesInterface.objects.paymentMethod.network != '' && $InvoicesInterface.objects.depositInfo}
			<Label text="Payment Amount" />
			<h2 class="d-flex ai-c gap-2 mb-3">
				{$InvoicesInterface.objects.depositInfo.amountFormatted}<span class="muted fs50 ns pa"
					>{$InvoicesInterface.objects.paymentMethod.coinCode}</span
				>
				<Button
					icon="clipboard"
					size="sm"
					kind="default"
					clipboard={$InvoicesInterface.objects.depositInfo.amountFormatted.toString()}
				/>
			</h2>
			<Label text="Payment Address" />
			<div class="d-flex gap-2 ai-c mb-3 mt-3">
				<!-- <QR size="80" value="{depositInfo["depositAddress"]}?amount={depositInfo.amountFormatted}" title="Payment Address" text="Asset: <b>{depositInfo["coinCode"]}</b><br><div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {depositInfo["coinCode"]} to this wallet address!</div>"/> -->
				<QR
					size="90"
					value={$InvoicesInterface.objects.depositInfo['depositAddress']}
					title="Payment Address"
					html="Asset: <b>{$InvoicesInterface.objects.depositInfo[
						'coinCode'
					]}</b><br>Network: <b>{$InvoicesInterface.objects.depositInfo['network']}</b></b><br>
                            <div class='alert alert-warning p5 mb-2 mt-3 fs90'>Only send {$InvoicesInterface
						.objects.depositInfo['coinCode']} ({$InvoicesInterface.objects.depositInfo[
						'network'
					]} network) to this wallet address!</div>"
				/>
				<div class="d-flex gap-2 ai-c">
					<span class="walletAddress t-6 fs100 nowrap lh-1"
						>{$InvoicesInterface.objects.depositInfo['depositAddress']}</span
					>
					<Button
						icon="clipboard"
						size="sm"
						kind="default"
						clipboard={$InvoicesInterface.objects.depositInfo['depositAddress']}
					/>
				</div>
			</div>
			<span class="db fs90 text-center alert alert-warning p5 b-r">
				<b
					>Transfer exact amount ({$InvoicesInterface.objects.depositInfo.amountFormatted}),
					otherwise transfer might get lost!</b
				>
				<br />
				Only transfer <b>{$InvoicesInterface.objects.depositInfo['coinCode']}</b> using
				<b>{$InvoicesInterface.objects.depositInfo['network']}</b>
				network to the address generated above!
				<br /><br />
				After payment is made, you can close this page.
			</span>
		{/if}
	</svelte:component>
{/if}

<style>
	:global(.invoiceTimer) {
		max-width: 180px;
	}
</style>
