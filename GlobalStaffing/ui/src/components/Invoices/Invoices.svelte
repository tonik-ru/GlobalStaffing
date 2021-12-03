<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Dates} from '../../services/utilities/Dates';
	import {Button,Context, DataGrid, Label, Link, Device} from './../../services/elements'
	import Invoice from './Invoice.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import PageTitle from './../PageTitle.svelte';
	import { device } from '../../services/utilities/general';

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

	let outgoingInvoices = [];
	let hasOutgoing = false;
	let incomingInvoices = [];
	let hasIncoming = false;
	async function loadAllInvoices() {
		const response = await fetch.POSTJSON("transactionsGetInvoices", {id:0});
		if (response.ok) {
			let invoicesListData = await response.json();
			
			/* temp-remove */
			//invoicesListData.invoices[0].isOwner = false;
			/* temp end*/

			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
				import('../MissingData.svelte').then(res => {
                    missingData = res.default;
                });
			}
			
			outgoingInvoices = []; //empty so on edit it doesn't add duplicated
			incomingInvoices = [];
			for (let invoice of invoicesListData.invoices) {
				if (invoice.isOwner) {
					outgoingInvoices.unshift(invoice);
					hasOutgoing = true;
				} else {
					incomingInvoices.unshift(invoice);
					hasIncoming = true;
				}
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
		}
	}

	const viewInvoice = (id) => {
		window.open("/invoice?url=" + id, '_blank');
	}

	const invoiceURL = (id) => {
		return window.location.origin + "/invoice?url=" + id;
	}

	const rowActions = (event,show) => {

		let target;
		if (event) {
			target = event.target.querySelector(".opacity0");
		}
		if (target) {
			show ? target.classList.add("opacity1") : target.classList.remove("opacity1");
		}

	}

</script>

<!-- ##################### -->

<PageTitle title="{!editInvoice ? "Invoices" : (!invoiceId || invoiceId == -1 ? "New Invoice" : "Invoice #" + invoiceId)}">
	<svelte:fragment slot="button">
		{#if !editInvoice}
			<Button text="New Invoice" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={()=>loadInvoice()}/>
		{/if}
	</svelte:fragment>
</PageTitle>

<div class="container mb-5">
	

	{#if hasIncoming && incomingInvoices.length > 0 && !editInvoice}
		<h6 class="mb-0 mb-md-3">Received Invoices</h6>
		<div class="mb-4 dt w100">
		<DataGrid search>
			<Device type="desktop,tablet">
				<div class="grid-header">
					<div class="grid-column">Invoice Date</div>
					<div class="grid-column">ID</div>
					<div class="grid-column">From</div>
					<div class="grid-column">Amount</div>
					<div class="grid-column">Status</div>
					<div class="grid-column action"></div>
				</div>
			</Device>
			{#each incomingInvoices as invoice}
				<div class="grid-row flex-wrap" on:mouseenter={(event)=>rowActions(event,true)} on:mouseleave={(event)=>rowActions(event,false)}>
					<div class="grid-column mor3 flex-1">
						<Device type="mobile"><Label text="Invoice Date" className="fs80 my-1"/></Device>
						<span class="db lh-1 dmt--1">{FormatString.Date(invoice["invoiceDate"])}</span>
						<span class="fs80 muted db lh-1">{Dates.DueDays(invoice["invoiceDate"], invoice["dueDate"])}</span>
					</div>
					<div class="grid-column mor1 mfs80 mw100"><Link text={invoice["id"]} onClick={()=>viewInvoice(invoice["publicURL"])}/></div>
					<div class="grid-column mor2 mfs110 mt-6 mw100">{invoice["toCustomer"]["company"]}</div>
					<div class="grid-column mor4 flex-1">
						<Device type="mobile"><Label text="Amount" className="fs80 m0 my-1"/></Device>
						{FormatString.Currency(invoice["totalValue"])}
					</div>
					<div class="grid-column mor5 flex-1">
						<Device type="mobile"><Label text="Status" className="fs80 my-1"/></Device>
						<Link kind="default" className="db fl cb" onClick={()=>showPaymentMehods(invoice["id"])}><InvoiceStatus status={invoice["invoiceStatus"]} /></Link>
					</div>
					<div class="grid-column action">
						<div class="d-flex gap-1 justify-content-end">
							<div class="d-flex gap-1 {$device.mobile ? "" : "opacity0"}">
								<Button size="sm" text="{invoice["invoiceStatus"] == 2 || invoice["invoiceStatus"] == 4 ? "Pay" : "View"}" kind="primary" data-tip="Pay Invoice" onClick={()=>viewInvoice(invoice["publicURL"])} />
								<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice["publicURL"]))} />
							</div>
						</div>
					</div>
				</div>
			{/each}
		</DataGrid>
		</div>
	{/if}



	{#if !editInvoice}
	{#if hasOutgoing && outgoingInvoices.length > 0}
		<h6 class="mb-0 mb-md-3">Outgoing Invoices</h6>
			<DataGrid search>
				<Device type="desktop,tablet">
					<div class="grid-header">
						<div class="grid-column">Invoice Date</div>
						<div class="grid-column">ID</div>
						<div class="grid-column">Client</div>
						<div class="grid-column">Amount</div>
						<div class="grid-column">Status</div>
						<div class="grid-column action"></div>
					</div>
				</Device>
				{#each outgoingInvoices as invoice}
				<div class="grid-row flex-wrap" on:mouseenter={(event)=>rowActions(event,true)} on:mouseleave={(event)=>rowActions(event,false)}>
					<div class="grid-column mor3 flex-1">
						<Device type="mobile"><Label text="Invoice Date" className="fs80 my-1"/></Device>
						{FormatString.Date(invoice["invoiceDate"])}
					</div>
					<div class="grid-column mor1 mfs80 mw100"><Link text={invoice["id"]} onClick={()=>viewInvoice(invoice["publicURL"])}/></div>
					<div class="grid-column mor2 mfs110 mt-6 mw100">{invoice["recipient"]["company"]}</div>
					<div class="grid-column mor4 flex-1">
						<Device type="mobile"><Label text="Amount" className="fs80 m0 my-1"/></Device>
						{FormatString.Currency(invoice["totalValue"])}
					</div>
					<div class="grid-column mor5 flex-1">
						<Device type="mobile"><Label text="Status" className="fs80 my-1"/></Device>
						<Link kind="default" className="db fl cb" onClick={()=>showPaymentMehods(invoice["id"])}><InvoiceStatus status={invoice["invoiceStatus"]} /></Link>
					</div>
					<div class="grid-column action">
						<div class="d-flex gap-1 justify-content-end">
								<Device type="desktop">
								<div class="d-flex gap-1 opacity0">
									<Button icon="eye" size="sm" kind="default" data-tip="View Invoice" onClick={()=>viewInvoice(invoice["publicURL"])} />
									<Button icon="clipboard" size="sm" kind="default" data-tip="Copy Invoice Link" clipboard={String(invoiceURL(invoice["publicURL"]))} />
									{#if invoice["invoiceStatus"] != 1 && invoice["invoiceStatus"] != 6}
										<Button icon="pencil-square-o" size="sm" kind="default" data-tip="Edit Invoice" onClick={()=>loadInvoice(invoice["id"])} />
									{/if}
								</div>
								</Device>
								<Context
									items={[
										invoice["invoiceStatus"] != 1 && invoice["invoiceStatus"] != 6 ? {text:"Edit Invoice", onClick: ()=>loadInvoice(invoice["id"])} : undefined,
										{text:"View Invoice", onClick: ()=>viewInvoice(invoice["publicURL"])},
										{text:"Payment Methods", onClick: ()=>showPaymentMehods(invoice["id"])},
										{text:"Delete", onClick:()=>deleteInvoice(invoice["id"])}
									]}/>
							</div>
					</div>
				</div>
				{/each}
			</DataGrid>
			<br><br><br>
		{:else}
			<svelte:component this={missingData} title="No Invoices" text="Add your first invoice." buttonText="New Invoice" onClick={()=>loadInvoice()}/>
		{/if}
	{:else}
		<svelte:component this={Invoice} bind:active={editInvoice} invoiceId={invoiceId} bind:passAction={passAction}/>
	{/if}


	{#if modalOpen && pm}
		<svelte:component this={modalComponent} title="Invoice Status" width="550" bind:open={modalOpen}  kind="noaction">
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
			<!-- {#if pm.invoiceStatus != 3 && pm.invoiceStatus != 5}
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
			{/if} -->
		</svelte:component>
	{/if}

</div>

