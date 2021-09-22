<script lang="ts">
	import _ from '../services/utilities/languages';
	import {writable} from 'svelte/store';
	import fetch from '../services/utilities/fetch'
	import {Unformat, FormatString} from '../services/utilities/format';
	import Dropdown from '../components/elements/Dropdown.svelte';
	import Input from '../components/elements/Input.svelte';
	import TextArea from '../components/elements/TextArea.svelte'
	import Button from '../components/elements/Button.svelte'
	import Toggle from '../components/elements/Toggle.svelte'

	/* Load App Data */
	/*
    Invalid = 0
    Existing = 1
    NewAdded = 2
    Updated = 3
    Deleted = 4
	*/

	let getData = writable(null);
	let workingData = null;
	let initialData = null;
	async function dataLoad() {
		if ($getData == null) {
			const response = await fetch.POST("/api/Site/transactionsGetInvoices", {id:-1,details:1})
			$getData = await response.json();  
			initialData = JSON.parse(JSON.stringify($getData)); // deep copy of data object to compare at save
			
			workingData = $getData;
			//workingData["invoices"][0]["items"][0]["price"] = 10;
		}
		console.log(workingData);
		return $getData;
	}
	const loadData = dataLoad(); 

	async function saveData() {
		compareArrays(initialData, workingData);
		const response = await fetch.POSTJSON("/api/Site/transactionsSaveInvoiceV2",workingData["invoices"][0]);
	}

	async function findObjectByType(obj, newObj) {
		if (obj == null) return;
		let a = Object.entries(obj);
		let b = newObj != undefined ? Object.entries(newObj) : [];
		for(let i in a){
			if(a[i][1] != null && typeof a[i][1] == 'object'){
				findObjectByType(a[i][1], b[i][1]);			
			} else if(a[i][1] != null && typeof a[i][1] != 'object'){
				if (obj["status"] == undefined) break;
				if (b[i] != undefined && b[i][1] != undefined) {
					if (a[i][1] !== b[i][1]  || a.length != b.length) {
						if (newObj["status"] != 4 && newObj["status"] != 2) { // not deleted and not new
							newObj["status"] = 3;
							break;
						}
					} 
				}
			}
		}
	};

	async function compareArrays(initialArray,newArray) {
		let a = initialArray;
		let b = newArray;
		let isDictionary = initialArray.constructor == Object ? true : false;
		if (isDictionary) {
			a = Object.entries(initialArray);
			b = Object.entries(newArray);
		}
		for (let i in a) {
			if (a[i][1] != null && typeof a[i][1] == "object") {
				findObjectByType(a[i][1], b[i][1]);
			} else if(a[i][1] != null && typeof a[i][1] != 'object'){
				if (newArray["status"] == undefined) break;
				if (b[i] != undefined && b[i][1] != undefined) {
					if (a[i][1] !== b[i][1]  || a.length != b.length) {
						if (newArray["status"] != 4 && newArray["status"] != 2) {  // not deleted and not new
							newArray["status"] = 3;
							break;
						}
					} 
				}
			}
		}
	}

	let selectedClient = null;
	let client = null;
	let receivingAccount = null;
	let itemsTotal : any = 0;
	const calcTotalAll = () => {
		itemsTotal = 0;
		for (let item of workingData.invoices[0].items) {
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
	
	{#if workingData != null}

		<div class="row mb-3">
			<div class="col-lg-6">
				<Dropdown items={workingData["recipient"]} className="mb-3" required placeholder="Client" label="Client" itemsConstructor="text:name,value:id" bind:selectedValue={selectedClient} on:select={()=> {workingData["invoices"][0]["fromProfileId"] = selectedClient; client = workingData["recipient"].find(a => a.id == selectedClient)}} />
				{#if client != null}
					<span class="form-label">Client Information</span>
					<div>{client.company}</div>
					<div>{client.email}</div>
				{/if}
			</div>
			<div class="col-lg-6">
				{#each workingData["invoices"] as invoice}
					<div class="d-flex gap-3 mb-4">
						<Input label="Invoice Date" type="date" placeholder="Invoice Date..." bind:value={invoice["invoiceDate"]} />
						<Input label="Due Date" type="date" placeholder="Due Date..." bind:value={invoice["dueDate"]} />
						<Input label="Expiration Date" type="date" placeholder="Expiration Date..." bind:value={invoice["expirationDate"]} />
					</div>
				{/each}
				<div class="accCoins mb-4">
					<span class="form-label db">Accepting Currencies</span>
					<div class="d-flex gap-2">
						{#each workingData["invoices"][0]["paymentMethods"] as coin, i}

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
				<Dropdown items={workingData["accounts"]} className="mb-4" label="Receiving Account" itemsConstructor="text:name,value:id" bind:selectedValue={receivingAccount} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-12">
				{#each workingData["invoices"] as invoice}
					{#each invoice["items"] as item,i}
						{#if item && item["status"] != 4} <!--4 means deleted-->
							<div class="d-flex flex-row gap-0 bg-white b-1 mb-2">
								<div class="w80">
									<div class="d-flex flex-row gap-3">
											<Input label="Item Name" bind:value={item["item"]} />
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
										<Button className="cb float-end" text="Delete Item" kind="link" size="xs" onClick={()=> invoice["items"][i]["status"] = 4} />
										{/if}
									</div>
								</div>
							</div>
						{/if}
					{/each}
					<Button text="+" kind="primary" onClick={()=> {invoice["items"].push({id:-1, status:2, price:0, qty:1}); workingData = $getData } } />
				{/each}
			</div>
		</div>
		<div class="row">
			<div class="col-2">
				<TextArea label="Additional Notes" multiline bind:value={workingData["invoices"][0]["memo"]}/>
			</div>
			<div class="col-10">
				<span class="fr cr t-6">Total: {itemsTotal}</span>
			</div>
		</div>

		<Button onClick={saveData} text="Save Invoice" />

		<pre>
			{JSON.stringify(workingData["invoices"][0], null, 2)}
		</pre>

	{/if}


</div>


