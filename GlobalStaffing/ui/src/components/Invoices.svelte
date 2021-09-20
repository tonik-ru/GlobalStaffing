<script lang="ts">
	import _ from '../services/utilities/languages';
	import { scale } from 'svelte/transition';
	import {writable} from 'svelte/store';
	import fetch from '../services/utilities/fetch'
	import {StoreSettings} from '../services/utilities/general'
	import {Unformat, FormatString} from '../services/utilities/format';
	import ApprovalsLoader from '../components/loaders/ApprovalsLoader.svelte';
	import Dropdown from '../components/elements/Dropdown.svelte';
    import DropdownGroup from '../components/elements/DropdownGroup.svelte';
	import Input from '../components/elements/Input.svelte';
	import TextArea from '../components/elements/TextArea.svelte'
	import Button from '../components/elements/Button.svelte'
	import Toggle from '../components/elements/Toggle.svelte'
	import Context from '../components/elements/Context.svelte';
	import OverlayBox from '../components/elements/Overlaybox.svelte'

	/* Load App Data */
	let getData = writable(null);
	let getDataRes = null;
	async function dataLoad() {
		if ($getData == null) {
			const response = await fetch.POST("/api/Site/transactionsGetInvoices", {id:-1,details:1})
			$getData = await response.json();  
			getDataRes = $getData;
		}
		console.log(getDataRes);
		
		return $getData;
	}
	let loadData = dataLoad(); 

	/*
	Public Enum eStatus
    Invalid = 0
    Existing = 1
    NewAdded = 2
    Updated = 3
    Deleted = 4
	End Enum
	*/

	async function sendAPI() {
		console.log(getDataRes);
		const response = await fetch.POSTJSON("/api/Site/transactionsSaveInvoiceV2",getDataRes)
		// $getData = await response.json();  
		// getDataRes = $getData;
	}


	let selectedClient = null;
	let client = null;
	let receivingAccount = null;
	let itemsTotal : any = 0;
	const calcTotalAll = () => {
		itemsTotal = 0;
		for (let item of getDataRes.invoices[0].items) {
			itemsTotal = (Number(Unformat.Currency(item["price"])) * item["qty"]) + Number(itemsTotal);
		}
		itemsTotal = FormatString.Currency(itemsTotal);
	}
	const calcItemTotal = (qty,price) => {
		let calc = Number(Unformat.Currency(price)) * Number(qty);
		return FormatString.Currency(calc)
	}
</script>

<!-- ##################### -->

<div class="container">
	
	{#if getDataRes != null}

		<div class="row mb-3">
			<div class="col-lg-6">
				<Dropdown items={getDataRes["recipient"]} className="mb-3" required placeholder="Client" label="Client" itemsConstructor="text:name,value:id" bind:selectedValue={selectedClient} on:select={()=> {getDataRes["invoices"][0]["fromCustomerID"] = selectedClient; client = getDataRes["recipient"].find(a => a.id == selectedClient)}} />
				{#if client != null}
					<span class="form-label">Client Information</span>
					<div>{client.company}</div>
					<div>{client.email}</div>
				{/if}
			</div>
			<div class="col-lg-6">
				{#each getDataRes["invoices"] as invoice}
					<div class="d-flex gap-3 mb-4">
						<Input label="Invoice Date" type="date" bind:value={invoice["invoiceDate"]} />
						<Input label="Due Date" type="date" bind:value={invoice["dueDate"]} />
						<Input label="Expiration Date" type="date" bind:value={invoice["expirationDate"]} />
					</div>
				{/each}
				<div class="accCoins mb-4">
					<span class="form-label db">Accepting Currencies</span>
					<div class="d-flex gap-2">
						{#each getDataRes["invoices"][0]["paymentMethods"] as coin, i}

						<Toggle
						checked={coin["status"] == 1 || coin["status"] == 2}
						onClick={()=> {
							coin["id"] == 0 ?
							(coin["status"] == 0 ? coin["status"] = 2 : coin["status"] = 0)
							:
							(coin["status"] == 1 ? coin["status"] = 4 : coin["status"] = 1)
						}}
								text="{coin["coinCode"]}"
								/>
						{/each}
					</div>
				</div>
				<Dropdown items={getDataRes["accounts"]} className="mb-4" label="Receiving Account" itemsConstructor="text:name,value:id" bind:selectedValue={receivingAccount} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-12">
				{#each getDataRes["invoices"] as invoice}
					{#each invoice["items"] as item,i}
						{#if item}
							<div class="d-flex flex-row gap-0 bg-white b-1 mb-2">
								<div class="w80">
									<div class="d-flex flex-row gap-3">
											<Input label="Item Name" bind:value={item["name"]} />
											<Input label="Quantity" type="number" bind:value={item["qty"]} onInput={calcTotalAll} />
											<Input label="Amount" format="currency" bind:value={item["price"]} onInput={calcTotalAll} />
									</div>
									<div class="d-flex flex-row gap-3">
			
										<Input label="Description" bind:value={item["description"]} />
									</div>
								</div>
								<div class="w20">
									<div class="me-2">
										<span class="form-label db text-end">Item Total</span>
										<span class="t-6 float-end text-end">{calcItemTotal(item["qty"], item["price"])}</span>
										{#if i > 0}
										<Button className="cb float-end" text="Delete Item" kind="link" size="xs" onClick={()=> {delete invoice["items"][i]; getDataRes = $getData}} />
										{/if}
									</div>
								</div>
							</div>
						{/if}
					{/each}
					<Button text="+" kind="primary" onClick={()=> {invoice["items"].push({"id": -1, qty:1, price:0}); getDataRes = $getData } } />
				{/each}
			</div>
		</div>
		<div class="row">
			<div class="col-2">
				<TextArea label="Additional Notes" multiline bind:value={getDataRes["invoices"][0]["memo"]}/>
			</div>
			<div class="col-10">
				<span class="fr cr t-6">Total: {itemsTotal}</span>
			</div>
		</div>

		<Button onClick={sendAPI} text="Save Invoice" />

		<pre>
			{JSON.stringify(getDataRes["invoices"][0], null, 2)}
		</pre>

	{/if}


</div>


