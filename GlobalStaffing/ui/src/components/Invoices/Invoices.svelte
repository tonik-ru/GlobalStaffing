<script lang="ts">
	import _ from '../../services/utilities/languages';
	import {writable} from 'svelte/store';
	import fetch from '../../services/utilities/fetch'
	import {Unformat, FormatString} from '../../services/utilities/format';
	import {Dropdown, Input, TextArea, Button, Toggle, SvgIcon, Context} from './../../services/elements'
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte'
	import Invoice from './Invoice.svelte';

	let editInvoice = false;

	let invoicesListData = null;
	async function loadAllInvoices() {
		console.log("list of invoices");
		const response = await fetch.POST("/api/Site/transactionsGetInvoices", {id:0});
		invoicesListData = await response.json();
		console.log(invoicesListData);	
	}

	loadAllInvoices();

	const loadInvoice = () => {
		editInvoice = true;
	}


</script>

<!-- ##################### -->

<div class="container">
	
	{#if !editInvoice}
		<Button text="New Invoice" kind="primary" size="lg" className="fr cb mb-3" onClick={()=>loadInvoice()} />
		{#if invoicesListData != null}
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
						<td>{invoice["invoiceDate"]}</td>
						<td>{invoice["id"]}</td>
						<td>{invoice["memo"]}</td>
						<td>{FormatString.Currency(10000)}</td>
						<td>Status...</td>
						<td class="action">
							<Context items={[{text:"Edit", onClick: ()=>loadInvoice}, {text:"Delete"}]} />
						</td>
					</tr>
					{/each}
				</tbody>
			</table>
		</div>
		{/if}
	{:else}
		<svelte:component this={Invoice}/>
	{/if}


</div>


