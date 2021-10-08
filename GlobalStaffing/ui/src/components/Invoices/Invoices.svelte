<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context, Table, SvgIcon, Label, Link} from './../../services/elements'
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte'
	import Invoice from './Invoice.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { fade } from 'svelte/transition';

/* 
Public Enum eInvoiceStatus As Integer
        None = 0
        Paid = 1
        NotPaid = 2
        Expired = 3
        PartialPaid = 4
        ExpiredPartialPaid = 5
    End Enum
*/

	
	let modalOpen = false;
	let modalComponent;

	let editInvoice = false;
	let invoiceId= -1;
	let missingData;
	let passAction = undefined;
	$: if (passAction != undefined) {
		if (passAction == "reload") loadAllInvoices();
		passAction = undefined;
	}

	let invoicesListData = null;
	async function loadAllInvoices() {
		const response = await fetch.POSTJSON("transactionsGetInvoices", {id:0});
		if (response.ok) {
			invoicesListData = await response.json();
			
			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
				import('../MissingData.svelte').then(res => {
                    missingData = res.default;
                });
			}
			console.log(invoicesListData);
			

		}
	}

	loadAllInvoices();

	const loadInvoice = (id?) => {
		invoiceId=id;
		editInvoice = true;
	}

	const deleteInvoice = async (id) => {
		const save = await fetch.SAVEJSON("transactionsSaveInvoiceV2", {id:id, status:4});
		if (save.ok) {
			loadAllInvoices();
		}
	}

	
	let pm;
	const showPaymentMehods = async (id) => {
		const response = await fetch.POSTJSON("transactionsGetInvoices", {id:id});
		if (response.ok) {
			let r = await response.json();
			pm = r.invoices[0];
			import('./../elements/Modal.svelte').then(component => {
				modalComponent = component.default;
				modalOpen = true;
			})
			console.log(pm);
		}
	}

	const viewInvoice = (id) => {
		window.open("/invoice?url=" + id, '_blank');
	}

	const invoiceURL = (id) => {
		return window.location.origin + "/invoice?url=" + id;
	}

	let showActions = false;
</script>

<!-- ##################### -->

<PageTitle title="{!editInvoice?"Invoices":"New Invoice"}">
	<svelte:fragment slot="button">
		{#if !editInvoice}
			<Button text="New Invoice" size="lg" className="btn-glow btn-wide" icon="plus" onClick={()=>loadInvoice()}/>
		{/if}
	</svelte:fragment>
</PageTitle>

<div class="container mb-5">
	
	{#if !editInvoice}
		{#if invoicesListData != null && invoicesListData.invoices != undefined && invoicesListData.invoices.length > 0}
			<Table id="invoiceList" search>
				<thead>
					<tr>
						<th>Date</th>
						<th>ID</th>
						<th>Client</th>
						<th>Amount</th>
						<th>Status</th>
						<th></th>
					</tr>
				</thead>
				<tbody>
					{#each invoicesListData["invoices"] as invoice}
					<tr on:mouseenter={()=>showActions=true} on:mouseleave={()=>showActions=false}>
						<td>{FormatString.Date(invoice["invoiceDate"])}</td>
						<td><Link text={invoice["id"]} onClick={()=>viewInvoice(invoice["publicURL"])}/> </td>
						<td>{invoice["recipient"]["company"]}</td>
						<td>{FormatString.Currency(invoice["totalValue"])}</td>
						<td><InvoiceStatus status={invoice["invoiceStatus"]} /></td>
						<td class="action">
							<div class="d-flex gap-1">
								<div class="d-flex gap-1 opacity0" class:opacity1={showActions}>
									<Button icon="eye" size="sm" kind="default" data-tip="View Invoice" onClick={()=>viewInvoice(invoice["publicURL"])} />
									<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice["publicURL"]))} />
									<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit Invoice" onClick={()=>loadInvoice(invoice["id"])} />
								</div>
								<Context
									items={[
										{text:"Edit Invoice", onClick: ()=>loadInvoice(invoice["id"])},
										{text:"View Invoice", onClick: ()=>viewInvoice(invoice["publicURL"])},
										{text:"Payment Methods", onClick: ()=>showPaymentMehods(invoice["id"])},
										{text:"Delete", onClick:()=>deleteInvoice(invoice["id"])}
									]}/>
							</div>
						</td>
					</tr>
					{/each}
				</tbody>
			</Table>
		{:else}
			<svelte:component this={missingData} title="No Invoices" text="Add your first invoice." buttonText="New Invoice" onClick={()=>loadInvoice()}/>
		{/if}
	{:else}
		<svelte:component this={Invoice} bind:active={editInvoice} invoiceId={invoiceId} bind:passAction={passAction}/>
	{/if}


	{#if modalOpen && pm}
		<svelte:component this={modalComponent} title="Payment Methods" width="650" bind:open={modalOpen}  kind="noaction">
			<Label text="Recipient Information" />
			<div class="row g-3 mb-4">
				<div class="col-12 col-lg-6">
					<span class="fs110 t-6 db">{pm["recipient"].company}</span>
					<span class="db">{pm["recipient"].address1}</span>
					<span class="db">{pm["recipient"].city} {pm["recipient"].state} {pm["recipient"].zip}</span>
					<span class="db">{pm["recipient"].email}</span>
					
				</div>
				<div class="col-12 col-lg-6 text-end">
					<span class="fs100 t-6 d-flex justify-content-end mb-1">
						<InvoiceStatus className="fs90 db" status={pm["invoiceStatus"]} />
					</span>
					<span class="fs90 db">Invoice Total: {FormatString.Currency(pm["totalValue"])}</span>
					{#if pm["totalPaid"] > 0}
					<span class="db fs90">Paid Amount: {pm["totalPaid"]}</span>
					{/if}
					<span class="db fs90">Due Date: {FormatString.Date(pm["dueDate"])}</span>
				</div>
			</div>
			<hr>
			<Label className="mt-4" text="Payment Addresses" />
			{#each pm["paymentMethods"] as payment}
				{#if payment["walletAddress"]}
				<div class="row mb-2 pb-1 g-2 bb-lightgrey">
					<div class="col-2 pe-3">
						<SvgIcon coinCode={payment["coinCode"]} size="xs" />
					</div>
					<div class="col-9 justify-content-center align-self-center ps-2">
						<span class="walletAddress t-6 fs80 nowrap lh-1">{payment["walletAddress"]}</span>
					</div>
					<div class="col-1">
						<Button icon="clipboard" size="sm" kind="default" clipboard={payment["walletAddress"]} />
					</div>
				</div>
				{/if}
			{/each}
		</svelte:component>
	{/if}

</div>

