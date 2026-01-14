<script lang="ts">
	import { eInvoiceStatus } from '$lib/services/misc/types';
	import _ from '$lib/services/utilities/languages';
	import { FormatString } from '$lib/services/utilities/format';
	import { Dates } from '$lib/services/utilities/dates';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Button, Context, Grid, Label, Link, Device, ModalHandler, Ticket } from '$lib/services/elements';
	import Invoice from './Invoice.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { device } from '$lib/services/utilities/general';
	import { Invoices, InvoicesInterface } from './services';
	import { onMount } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { goto } from '$app/navigation';
	import { gotoAdvanced } from '$lib/services/utilities/urls';

	const invoices = new Invoices();

	let isMounted = false;
	onMount(async () => {
		await invoices.loadInvoices();
		isMounted = true;
	});

	const viewInvoice = (id: string | number) => {
		// goto('/invoice?url=' + id);
		console.log('%csrclibcomponentsInvoicesInvoices.svelte:29 id', 'color: #007acc;', id);
		gotoAdvanced('/invoice', { url: id });
		// window.open('/invoice?url=' + id, $permissions.isLoggedIn ? '_self' : '_blank');
	};

	const invoiceURL = (id: string | number) => {
		return window.location.origin + '/invoice?url=' + id;
	};

	const rowActions = (event: any, show: boolean) => {
		let target;
		if (event) {
			target = event.target.querySelector('.opacity0');
		}
		if (target) {
			show ? target.classList.add('opacity1') : target.classList.remove('opacity1');
		}
	};

	const handleMouseEvent = (b: boolean) => (event: any) => {
		rowActions(event, b);
	};
</script>

<!-- ##################### -->

<div class="">
	{#if isMounted}
		{#key $InvoicesInterface.timestamp}
			{#if $InvoicesInterface.objects.incomingInvoices.length}
				<h6 class="mb-0 lg:mb-4">Pending Payment Requests</h6>
				<div class="dt mb-4 w-full!">
					<Grid search sortable>
						{#if $device.desktop}
							<div class="g-h">
								<div class="g-c">Invoice Date</div>
								<div class="g-c">ID</div>
								<div class="g-c">From</div>
								<div class="g-c">Amount</div>
								<div class="g-c">Status</div>
								<div class="g-c action" />
							</div>
						{/if}
						{#each $InvoicesInterface.objects.incomingInvoices as invoice}
							<div class="g-r flex-wrap" on:mouseenter={handleMouseEvent(true)} on:mouseleave={handleMouseEvent(false)} role="button" tabindex="0">
								<div class="g-c mor3 flex-1">
									{#if $device.mobile}
										<Label text="Invoice Date" className="fs80 my-1" />
									{/if}
									<span class="db lh-1 dmt--1">{FormatString.Date(invoice['invoiceDate'])}</span>
									<span class="fs80 muted db lh-1">{Dates.DueDays(invoice['invoiceDate'], invoice['dueDate'])}</span>
								</div>
								<div class="g-c mor1 mfs80 mw100"><Link text={invoice['id'].toString()} onClick={() => viewInvoice(invoice['publicURL'])} /></div>
								<div class="g-c mor2 mfs110 mw100 mt-6">
									<span class="db lh-1 w-full!">{invoice['toCustomer']['company']}</span>
									{#if invoice.memo}
										<span class="dib lh-1 fs75 text-muted mt-1" data-tip={invoice.memo}>
											{#if invoice.memo.length > 50}
												{invoice.memo.substring(0, 50) + '...'}
											{:else}
												{invoice.memo}
											{/if}
										</span>
									{/if}
								</div>
								<div class="g-c mor4 flex-1">
									{#if $device.mobile}
										<Label text="Amount" className="fs80 m0 my-1" />
									{/if}
									{FormatString.Currency(invoice['totalValue'])}
								</div>
								<div class="g-c mor5 flex-1">
									{#if $device.mobile}
										<Label text="Status" className="fs80 my-1" />
									{/if}
									<Link kind="default" className="db fl cb" onClick={() => invoices.showPaymentMehods(invoice['id'])}><InvoiceStatus status={invoice['invoiceStatus']} /></Link>
								</div>
								<div class="g-c action">
									<div class="flex justify-end gap-1">
										<div class="flex gap-1 {$device.mobile ? '' : 'opacity0'} items-center">
											<Button
												size="xs"
												text={invoice['invoiceStatus'] == 2 || invoice['invoiceStatus'] == 4 ? 'Open Invoice' : 'Open Invoice'}
												kind="primary"
												onClick={() => viewInvoice(invoice['publicURL'])}
											/>
											<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice['publicURL']))} />
										</div>
									</div>
								</div>
							</div>
						{/each}
					</Grid>
				</div>
			{/if}

			{#if $InvoicesInterface.objects.outgoingInvoices.length}
				<h6 class="mb-0 lg:mb-4">Outgoing Requests</h6>
				<Grid search sortable modeMobile="table" mobileColumnsIndex="0,1,2,5">
					<div class="g-h">
						<div class="g-c">Invoice Date</div>
						<div class="g-c">ID</div>
						<div class="g-c">Client</div>
						<div class="g-c">Amount</div>
						<div class="g-c">Status</div>
						<div class="g-c action" />
					</div>
					{#each $InvoicesInterface.objects.outgoingInvoices as invoice}
						<div class="g-r flex-wrap" on:mouseenter={handleMouseEvent(true)} on:mouseleave={handleMouseEvent(false)} role="button" tabindex="0">
							<div class="g-c mor3 flex-1">
								{FormatString.Date(invoice['invoiceDate'])}
							</div>
							<div class="g-c mor1 mfs80 mw100"><Link text={invoice['id'].toString()} onClick={() => viewInvoice(invoice['publicURL'])} /></div>
							<div class="g-c mor2 mfs110 mw100 mt-6">{invoice['recipient']['company']}</div>
							<div class="g-c mor4 flex-1">
								{#if !invoice['totalValue'] && invoice['discount']}
									{FormatString.Currency(invoice['discount'])}
								{:else}
									{FormatString.Currency(invoice['totalValue'])}
								{/if}
							</div>
							<div class="g-c mor5 flex-1">
								<Link kind="default" className="flex items-center fs80 fl cb" onClick={() => invoices.showPaymentMehods(invoice['id'])}>
									<InvoiceStatus status={invoice['invoiceStatus']} />
								</Link>
							</div>
							<div class="g-c action">
								<div class="flex justify-end gap-1">
									{#if $device.desktop}
										<div class="opacity0 flex items-center gap-1">
											<Button icon="eye" size="sm" kind="default" data-tip="View Invoice" onClick={() => viewInvoice(invoice['publicURL'])} />
											<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice['publicURL']))} />
											{#if invoice['invoiceStatus'] != 1 && invoice['invoiceStatus'] != 6 && invoice['invoiceStatus'] != 4}
												<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit Invoice" onClick={() => goto('/invoices/edit?id=' + invoice['id'])} />
												<!--invoices.loadInvoice(invoice)-->
											{/if}
										</div>
									{/if}
									<Context
										items={[
											invoice['invoiceStatus'] != 1 && invoice['invoiceStatus'] != 4 ? { text: 'Edit Invoice', onClick: () => goto('/invoices/edit?id=' + invoice['id']) } : null,
											{ text: 'View Invoice', onClick: () => viewInvoice(invoice['publicURL']) },
											{ text: 'Find Unclaimed Transaction', onClick: () => invoices.findUnclaimed(invoice['id']) },
											{ text: 'Settle Invoice', onClick: () => invoices.markSettled(invoice['id']) },
											{ text: 'Delete', onClick: () => invoices.deleteInvoice(invoice['id']) }
										]}
									/>
								</div>
							</div>
						</div>
					{/each}
				</Grid>
				<br /><br /><br />
			{:else if $InvoicesInterface.states.missingData}
				<MissingData title="No Requests" text="Add your first request." buttonText="New Request" onClick={() => goto('/invoices/new')} />
			{/if}
		{/key}

		{#if $InvoicesInterface.objects.modal && $InvoicesInterface.objects.modal.modalOpen && $InvoicesInterface.objects.paymentMethods}
			<ModalHandler kind="crystal" title="Invoice Status" width="550" bind:open={$InvoicesInterface.objects.modal.modalOpen} message>
				<Label text="Recipient Information" />
				<div class="row g-3 mb-4">
					<div class="col-lg-6 col-12">
						<span class="fs110 t-6 db">{$InvoicesInterface.objects.paymentMethods['recipient'].company ?? ''}</span>
						<span class="db">{$InvoicesInterface.objects.paymentMethods['recipient'].address1 ?? ''}</span>
						<span class="db"
							>{$InvoicesInterface.objects.paymentMethods['recipient'].city ?? ''}
							{$InvoicesInterface.objects.paymentMethods['recipient'].state ?? ''}
							{$InvoicesInterface.objects.paymentMethods['recipient'].zip ?? ''}</span
						>
						<span class="db">{$InvoicesInterface.objects.paymentMethods['recipient'].emailAddress ?? ''}</span>
					</div>
					<div class="col-lg-6 col-12 text-right">
						<span class="fs100 t-6 mb-1 flex justify-end">
							<InvoiceStatus className="fs90 db" status={$InvoicesInterface.objects.paymentMethods['invoiceStatus']} />
						</span>
						<span class="fs90 db">Invoice Total: {FormatString.Currency($InvoicesInterface.objects.paymentMethods['totalValue'])}</span>
						{#if $InvoicesInterface.objects.paymentMethods['totalPaid'] > 0}
							<span class="db fs90">Paid Amount: {$InvoicesInterface.objects.paymentMethods['totalPaid']}</span>
						{/if}
						<span class="db fs90">Due Date: {FormatString.Date($InvoicesInterface.objects.paymentMethods['dueDate'])}</span>
					</div>
				</div>
			</ModalHandler>
		{/if}

		{#if $InvoicesInterface.unclaimedTransactions && $InvoicesInterface.unclaimedTransactions.length > 0}
			<ModalHandler
				kind="crystal"
				title="Map Transaction to Invoice"
				validate="mapTransactionsList"
				width="800"
				bind:open={$InvoicesInterface.unclaimedModal}
				on:submit={() => invoices.mapUnclaimer()}
			>
				{#if $InvoicesInterface.unclaimedCurrentInvoice}
					<table class="styled wa tiny ss mb-5 bg-white">
						<tr>
							<td>Invoice ID:</td>
							<td>{$InvoicesInterface.unclaimedCurrentInvoice.id}</td>
						</tr>
						<tr>
							<td>Invoice Amount:</td>
							<td>{FormatString.Currency($InvoicesInterface.unclaimedCurrentInvoice.totalValue)}</td>
						</tr>
						<tr>
							<td>Invoice Date:</td>
							<td>{FormatString.Date($InvoicesInterface.unclaimedCurrentInvoice.invoiceDate)}</td>
						</tr>
						<tr>
							<td>Recipient:</td>
							<td
								>{$InvoicesInterface.unclaimedCurrentInvoice.recipient.name}{$InvoicesInterface.unclaimedCurrentInvoice.recipient.emailAddress
									? ` (${$InvoicesInterface.unclaimedCurrentInvoice.recipient.emailAddress})`
									: ''}</td
							>
						</tr>
					</table>

					<h6>Unclaimed Transactions:</h6>
					<p>We found these unclaimed transactions that you can map to your invoice.</p>
					<div id="mapTransactionsList" class="mt-4 flex flex-col gap-2">
						{#each $InvoicesInterface.unclaimedTransactions as transaction, i}
							{#if i < 21}
								<Ticket value={transaction.txId} selectable group="a1" on:select={() => invoices.selectUnclaimedTransaction(transaction)}>
									<div class="flex flex-col gap-1">
										<span class="t-6 lh-1 ns {transaction.matchPercent > 80 ? 'fs120 text-success' : transaction.matchPercent > 50 ? 'fs110 text-warning' : 'fs100 text-danger'}">
											<span>{transaction.matchPercent}%</span> match
										</span>
										<span class="lh-1 fs100 mb-1">
											<span class="text-muted ns">Amount: </span>{FormatString.Currency(transaction.amountFiat)} ({transaction.amount + ' ' + transaction.coinCode})
										</span>
										<span class="lh-1 fs80"><span class="text-muted ns">Network: </span>{transaction.network}</span>
										<span class="lh-1 fs80"><span class="text-muted ns">TXID: </span>{transaction.txId}</span>
									</div>
								</Ticket>
							{/if}
						{/each}
					</div>
				{/if}
			</ModalHandler>
		{/if}
	{:else}
		<InvoiceLoader />
		<ActivityLoader />
	{/if}
</div>
