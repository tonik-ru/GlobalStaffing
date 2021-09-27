<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context} from './../../services/elements'
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte'
	import Invoice from './Invoice.svelte';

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
		console.log("list of invoices");
		const response = await fetch.POST("/api/Site/transactionsGetInvoices", {id:0});
		if (response.ok) {
			invoicesListData = await response.json();
			
			if (invoicesListData.invoices != undefined && invoicesListData.invoices.length == 0) {
				import('../MissingData.svelte').then(res => {
                    missingData = res.default;
                });
			}
			

		}
	}

	loadAllInvoices();

	const loadInvoice = (id?) => {
		invoiceId=id;
		editInvoice = true;
	}

	const deleteInvoice = async (id) => {
		const save = await fetch.SAVEJSON("/api/Site/transactionsSaveInvoiceV2", {id:id, status:4});
		loadAllInvoices();
	}

</script>

<!-- ##################### -->

<div class="container">
	
	{#if !editInvoice}
		<Button text="New Invoice" kind="primary" size="lg" className="fr cb mb-3" onClick={()=>loadInvoice()} />
		{#if invoicesListData != null && invoicesListData.invoices != undefined && invoicesListData.invoices.length > 0}
			<div class="grid_regular borderRadius shadow-normal">
				<table id="invoiceList" class="cell-valignMiddle">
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
						<tr>
							<td>{FormatString.Date(invoice["invoiceDate"])}</td>
							<td>{invoice["id"]}</td>
							<td>{invoice["recipient"]["name"]}</td>
							<td>{FormatString.Currency(invoice["totalValue"])}</td>
							<td>Status...</td>
							<td class="action">
								<Context
									items={[
										{text:"Edit", onClick: ()=>loadInvoice(invoice["id"])},
										{text:"Delete", onClick:()=>deleteInvoice(invoice["id"])}
									]}/>
							</td>
						</tr>
						{/each}
					</tbody>
				</table>
			</div>
		{:else}
			<svelte:component this={missingData} title="No Invoices" text="Add your first invoice." buttonText="New Invoice" onClick={()=>loadInvoice()}/>
		{/if}
	{:else}
		<svelte:component this={Invoice} bind:active={editInvoice} invoiceId={invoiceId} bind:passAction={passAction}/>
	{/if}


</div>


