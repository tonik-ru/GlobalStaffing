<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import { FormatString } from '../../services/utilities/format';
	import {Dropdown, Input, TextArea, Button, Link, Label, ModalHandler} from './../../services/elements';
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte'
	import InvoiceStatus from './InvoiceStatus.svelte';
	import { Invoices, Recipient, InvoicesInterface, itemsTotal } from './services';
	import { onMount } from 'svelte';

	export let active = false;
	export let passAction = null;
	export let invoiceId = -1;

	let workingData = null;
	let initialData = null; // deep copy of data object to compare at save
	let selectedClient = null;
	let recipient = null;
	let modalComponent;
	let modalOpen = false;
	let modalTitle = '';
	let passData;
	let modalCloseEvent;

	let coreInvoices = new Invoices;
	let coreRecipient = new Recipient;

	const loadNewInvoice = async () => {
		await coreInvoices.loadNewInvoice(invoiceId);
		workingData = $InvoicesInterface.data.workingData;
		initialData = $InvoicesInterface.data.initialData;
	}

	onMount(async() => {
		loadNewInvoice();
	})

	const reloadRecipients = async () => {
		console.log("reload recipients");
		let rememberRecipient = selectedClient;
		let res = await coreInvoices.loadNewInvoice(invoiceId);
		if (res) {
			workingData.recipient = res.recipient;
			await recipientSelect();
			selectedClient = rememberRecipient;
		}
	}

	const recipientSelect = async () => {
		coreRecipient.recipientSelect(selectedClient);
		recipient = $InvoicesInterface.data.recipient;

		if($InvoicesInterface.objects.modal && $InvoicesInterface.objects.modal.selectCustomerModal){
				import('./SelectCustomerModal.svelte').then(component => {
					modalComponent = component.default;
					modalOpen = true;
					passData = $InvoicesInterface.objects.modal.passData;
				})			
		}
		// console.log("select recipients");
		// workingData["invoices"][0]["addressID"] = selectedClient;
		// recipient = workingData["recipient"].find(a => a.id == selectedClient);

		// if (!recipient) return;
		// let linkedCusID = recipient["linkedCustomerID"];
		// if (linkedCusID != 0) {
		// 	workingData["invoices"][0]["fromCustomerID"] = linkedCusID;
		// } else {
		// 	let res = await coreRecipient.searchPublicCompanies(recipient);
		// 	if(res){
		// 		let [detailedRecipient, cJson] = res;
		// 		import('./SelectCustomerModal.svelte').then(component => {
		// 			modalComponent = component.default;
		// 			modalOpen = true;
		// 			passData = {recipient: detailedRecipient.recipients[0], companies: cJson.customers};
		// 		})
		// 	}
		// }
	}

	const addNewRecipient = (id=null) => {
		import('./NewCustomerModal.svelte').then(component => {
			modalComponent = component.default;
			modalOpen = true;
			if (id) { passData=id; } 
			else { passData = ""; }
		});
	}
	
	const invoiceSaved = (event) => {
		import('./InvoiceSaveConfirm.svelte').then(component => {
			modalComponent = component.default;
			modalOpen = true;
			passData = event.detail.detail;
			modalCloseEvent = ()=> {
				active = false;
				passAction = "reload";

			}
		});
		// modalTitle = "Invoice Created Successfully.";
		// modalOpen = true;
		// passData = event.detail.detail;
	}

</script>

<!-- ##################### -->

<div id="invoice" class="container">

	{#if workingData != null && active}

		{#if invoiceId > -1}
		<div class="row justify-content-end align-items-end flex-column mb-5">
			<span class="db fr cb wa invoiceStatus t-6 mb-2"> <InvoiceStatus status="{workingData.invoices[0].invoiceStatus}" /></span>
			{#if workingData.invoices[0].invoiceStatus == 4}
				<span class="db fr cb wa text-success fs110"><span class="muted">Paid Amount:</span> <b>{FormatString.Currency(workingData.invoices[0].totalPaid)}</b></span>
			{/if}
			<span class="db fr cb wa fs110"><span class="muted">Due Amount:</span> <b>{FormatString.Currency(Number(workingData.invoices[0].totalValue) - workingData.invoices[0].totalPaid)}</b></span>

		</div>
		{/if}

		<div class="row mb-3 g-4">
			<div class="col-lg-6">
				<div class="d-flex align-items-end mb-3 gap-1">
					<Dropdown id="invoiceRecipient" search items={workingData["recipient"]} disabled={workingData.invoices[0].invoiceStatus == 6} required placeholder="Select {_.GetLabel("Recipient")}" label="{_.GetLabel("Recipient")}" itemsConstructor="text:name,value:id" bind:selectedValue={selectedClient} on:select={()=> recipientSelect()} />
					<div class="df gap-1">
						{#if recipient != null}
							<Button kind="default" icon="pencil-square-o" size="lg" text="{_.GetLabel("Edit")}" onClick={()=>addNewRecipient(recipient.id)}/>
						{/if}
						<Button kind="default" icon="add-plus" size="lg" text="{_.GetLabel("add")}" onClick={()=>addNewRecipient()} />
					</div>
				</div>
				{#if recipient != null}
					<Label text="Client Information"/>
					<div>{recipient.company}</div>
					<div>{recipient.address1}</div>
					{#if recipient.state}
						<div>{recipient.city} {recipient.state} {recipient.zip}</div>
					{/if}
					<div>{recipient.country}</div>
					<div>{recipient.email}</div>
				{/if}
			</div>
			<div class="col-lg-6">
				{#each workingData["invoices"] as invoice}
					<div class="d-flex gap-3 mb-4">
						<!-- <Daterange /> -->
						
						<Input required label="{_.GetLabel("Invoice Date")}" size="lg" type="date" placeholder="Invoice Date..." bind:value={invoice["invoiceDate"]} />
						<Input required label="{_.GetLabel("Due Date")}" size="lg" type="date" placeholder="Due Date..." bind:value={invoice["dueDate"]} />
						<Input required label="{_.GetLabel("Expiration Date")}" size="lg" type="date" max={invoice["invoiceDate"]} placeholder="Expiration Date..." bind:value={invoice["expirationDate"]} />
					</div>
				{/each}
				<Dropdown id="toAccountDD" disabled={workingData.invoices[0].invoiceStatus == 6} required items={workingData["accounts"]} className="mb-4" label="{_.GetLabel("RecAcc")}" itemsConstructor="text:name,value:id" bind:selectedValue={workingData.invoices[0].toAccountID} />
			</div>
		</div>
		<div class="bg-white p-3 ss">
			<div class="row mb-4">
				<div class="col-12">
					{#each workingData["invoices"] as invoice}
						{#each invoice["items"] as item,i}
							{#if item && item["status"] != 4} <!--4 means deleted-->
								<div class="d-flex flex-row gap-0 bg-white mb-3 b-r">
									<div class="d-flex w100">
										<div class="flex-1">
											<div class="row g-0">
												<div class="col-md-8">
													<Input required label="{_.GetLabel("ItmN")}" className="w100" componentClass="bbl0 btr0 bbr0 p-r focus-z3" bind:value={item["item"]} />
												</div>
												<div class="col-md-2">
													<Input required label="{_.GetLabel("Quantity")}" className="w100" componentClass="btr0 bbr0 btl0 bbl0 p-r focus-z3" type="number" bind:value={item["qty"]} onInput={ coreInvoices.calcTotalAll} />
												</div>
												<div class="col-md-2">
													<Input required label="{_.GetLabel("Amount")}" className="w100" format="currency" componentClass="btl0 bbl0 bbr0 p-r focus-z3" bind:value={item["price"]} onInput={coreInvoices.calcTotalAll} />
												</div>
											</div>
											<div class="d-flex flex-row">
												<TextArea placeholder="{_.GetLabel("Description")}" className="w100" componentClass="btl0 btr0 bt-0 p-r focus-z3" bind:value={item["description"]} />
											</div>
										</div>
	
										<div class="w20 d-flex flex-column">
											<span class="form-label db text-end">{_.GetLabel("ItmT")}</span>
											<div class="bg-lightgrey h-100 p-3 b-r-t-r b-r-b-r">
												<span class="t-6 float-end text-end">{coreInvoices.calcItemTotal(item["qty"], item["price"])}</span>
												{#if i > 0}
												<Link className="cb float-end" kind="danger" iconSize="xxxs" icon="trash-o" text="Delete Item" onClick={()=> invoice["items"][i]["status"] = 4} />
												{/if}
											</div>
										</div>
	
									</div>
								</div>
							{/if}
						{/each}
						<Button icon="add-plus" text="{_.GetLabel("add") + " " + _.GetLabel("item")}" size="md" kind="primary light" onClick={()=> {invoice["items"].push({id:-1, status:2, price:0, qty:1}); workingData = workingData } } />
					{/each}
				</div>
			</div>
			<div class="row">
				<div class="col-3">
					<TextArea label="{_.GetLabel("AddiNts")}" multiline bind:value={workingData["invoices"][0]["memo"]}/>
				</div>
				<div class="col-9">
					<span class="fr cr t-6">{_.GetLabel("Total")}: {$itemsTotal}</span>
					<span class="muted f-i fr cr fs80">Total excluding possible fees.</span>
					{#if $InvoicesInterface.states.warnEditAwaitPayment}
						<div class="alert alert-warning fs80 fr cb p5 mt-2" style="max-width: 250px;">
							Invoice payment processing. Changing amount won't show on recipients' invoice.
						</div>
					{/if}
				</div>
			</div>
		</div>

		
		<div class="invoicePM mb-5">
			{#if workingData["invoices"][0].invoiceStatus != 3 && workingData["invoices"][0].invoiceStatus != 5} <!-- not expired or partially paid expired-->

			{/if}
		</div>
					
		<div class="d-flex gap-2">
			<Button
				size="lg"
				text="Save Invoice"
				validate="invoice"
				postURL={"transactionsSaveInvoiceV2"}
				postJSON={[workingData["invoices"][0],initialData["invoices"][0]]}
				on:submit={invoiceSaved}
				/>
			<Button size="lg" kind="default" text="{_.GetLabel("cancel")}" onClick={()=>active=false} />
		</div>

		{#if modalOpen}
		<svelte:component
			this={modalComponent}
			bind:open={modalOpen}
			data={passData}
			bind:passAction={passAction}
			on:newRecipient={()=>addNewRecipient()}
			on:save={()=>reloadRecipients()}
			on:close={typeof modalCloseEvent == "function" ? ()=>modalCloseEvent() : undefined}
		/>
		<!-- <ModalHandler
		bind:open={modalOpen} 
		type="Modal"
		title={modalTitle} 
		width="600" 
		kind="success" 
		
		/> -->

		{/if}
	{:else}
		<InvoiceLoader/>
	{/if}

</div>

<style>
	.invoicePM {max-width: 430px;}
	:global(.invoiceStatus) {font-size:18px; line-height: 18px;}
	:global(.invoiceStatus svg) {width:22px !important; height:22px !important;}
</style>
