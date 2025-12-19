<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Modal, Input, Dropdown, Tabs, Phone, Label, Button } from '$lib/services/elements';
	import { createEventDispatcher, onMount } from 'svelte';
	import { Validate } from '$lib/services/utilities/validate';
	import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
	import { Recipient } from './services';
	import { recipientGet } from '$lib/components/Invoices/services';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import Checkbox from '../elements/Checkbox.svelte';

	export let open = false;
	export let title = 'New Customer';
	export let text = '';
	export let data: number;
	export let isClone = false;

	const dispatch = createEventDispatcher();

	let id = data ? data : -1;

	let recipient: iAddress;
	let fullRecipient: any;
	let countries: any;
	let states: any;
	let activeComponent = 'Contact';
	let coreRecipient = new Recipient();

	$: linkCustomerRequested = false;
	$: linkCustomersList = [] as iCustomerView1[];
	$: linkCustomSelectedID = 0;

	onMount(async () => {
		const res: any = await recipientGet(id, isClone);
		fullRecipient = res.fullRecipient;
		recipient = res.recipient;
		countries = await getCountries();
		if (data > 0) {
			title = 'Edit Recipient';
		}
	});

	const getState = async (country: string) => {
		states = await getStates(country);
	};

	const saveRecipient = async () => {
		let valid = await Validate('newCustomer');
		if (!valid) return false;
		if (linkCustomSelectedID > 0) {
			recipient.linkedCustomerID = linkCustomSelectedID;
		}
		if (await coreRecipient.saveRecipient(recipient)) {
			open = false;
			dispatch('save');

			// if (linkCustomer) {
			// 	await coreRecipient.searchPublicCompanies(recipient);
			// }
		} else {
			alert('Error saving customer');
		}
	};

	const initLinkCustomer = async () => {
		const links = await coreRecipient.searchPublicCompanies(recipient);
		console.log('%csrclibcomponentsInvoicesRecipientModal.svelte:63 links', 'color: #007acc;', links);
		if (links?.cJson.customers && links?.cJson.customers.length) {
			linkCustomersList = links?.cJson.customers;
		} else {
			linkCustomersList = [];
		}
		linkCustomerRequested = true;
	};

	const unlinkCustomer = async () => {
		recipient.linkedCustomerID = 0;
		linkCustomSelectedID = 0;
		await saveRecipient();
	};

	const defaultBankCountry = () => {
		if (recipient && !recipient.bankCountry && recipient.country) {
			recipient.bankCountry = recipient.country;
		}
	};
</script>

{#if open && recipient != undefined}
	<svelte:component this={Modal} bind:open kind="form" width={900} {title} {text} on:close={() => dispatch('close')} on:submit={() => saveRecipient()}>
		<Tabs
			full
			className="mb-4"
			tabs={[
				{ title: 'Contact', name: 'Contact' },
				{ title: 'Banking', name: 'Banking' },
				{ title: 'Accounting', name: 'Accounting', visibility: Boolean(fullRecipient.qboExists) }
			]}
			bind:activeComponent
		/>
		<div id="newCustomer">
			<div class="row w-full! {activeComponent == 'Contact' ? '' : 'dn'}">
				<div class="col-lg-6 col-12">
					<div class="mb-3">
						<Input bind:value={recipient.name} required label="Name" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.emailAddress} type="email" label="Email Address" required={recipient.bankAccountNum ? true : false} />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.company} label="Company or Full Name" required={recipient.bankAccountNum ? true : false} />
					</div>
					<div class="mb-3">
						<Phone label="Phone" bind:fullNumber={recipient.phone} />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.ein} label="Tax ID" required={recipient.bankAccountNum ? true : false} />
					</div>
					<div class="mb-3">
						<Dropdown
							label="Category"
							forceDefault={[{ Value: 'None', ID: 0 }]}
							bind:selectedValue={recipient.categoryID}
							items={fullRecipient.addressCategories}
							itemsConstructor="text:Value,value:ID"
						/>
					</div>
				</div>
				<div class="col-lg-6 col-12">
					<div class="mb-3">
						<Dropdown
							id="rec_country"
							allowInitialRun
							required={recipient.bankAccountNum}
							search
							flags
							addressAutocomplete={{
								addressInputID: 'rec_address1',
								postcodeInputID: 'rec_zip',
								stateSelectID: 'rec_state',
								cityInputID: 'rec_city'
							}}
							label="Country"
							bind:selectedValue={recipient.country}
							placeholder={_.GetLabel('Choose a country')}
							items={countries}
							on:select={() => {
								getState(recipient.country);
								defaultBankCountry();
							}}
							itemsConstructor="text:name,value:code"
						/>
					</div>
					<div class="mb-3">
						<Input id="rec_address1" bind:value={recipient.address1} required={recipient.bankAccountNum ? true : false} label="Address 1" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.address2} label="Address 2" />
					</div>
					<div class="mb-3">
						<Input id="rec_city" bind:value={recipient.city} required={recipient.bankAccountNum ? true : false} label="City" />
					</div>
					<div class="mb-3">
						<Dropdown
							id="rec_state"
							required={recipient.bankAccountNum}
							search
							label="State"
							items={states}
							allowProgrammaticUpdate
							bind:selectedValue={recipient.state}
							placeholder="Choose a state"
							itemsConstructor="text:Value,value:ID"
						/>
					</div>
					<div class="mb-3">
						<Input id="rec_zip" bind:value={recipient.zip} required={recipient.bankAccountNum ? true : false} label="Zip" />
					</div>
				</div>

				<div class="row">
					<div class="col-12">
						<Label text="Linked Customer" />
						{#if recipient.linkedCustomerID}
							<div class="mb-2 flex items-center gap-1">
								<SvgIcon icon="check-circle-green" size={16} /><span class="fs90 t-6">Customer ID {recipient.linkedCustomerID} Linked</span>
							</div>
							<Button text="Unlink" kind="default" size="sm" className="wfc" onClick={unlinkCustomer} />
						{:else}
							<div class="flex flex-col gap-2">
								<Button text="Find Customers To Link" disabled={recipient.name ? false : true} kind="default" icon="link" className="wfc" onClick={initLinkCustomer} />
								{#if linkCustomersList.length}
									{#key linkCustomersList}
										<div class="db mb-2">
											<Dropdown label="Select Customer To Link" className="mb-5" items={linkCustomersList} itemsConstructor="text:name,value:id" search bind:selectedValue={linkCustomSelectedID} />
										</div>
									{/key}
								{/if}
								{#if linkCustomerRequested && !linkCustomersList.length}
									<span class="t-6 db">No matching customer available to link.</span>
								{/if}
								<!-- <Checkbox text="Link a customer" bind:checked={linkCustomer} /> -->
								<!-- {#if linkCustomer}
									<span class="t-6 fs90">Save a customer to initiate a customer linking search.</span>
								{/if} -->
								<!-- <Button text="Link a Customer" size="xs" kind="default" icon="link" iconSize={11} /> -->
							</div>
						{/if}
					</div>
				</div>
			</div>

			<div class="row w-full! {activeComponent == 'Banking' ? '' : 'dn'}">
				<div class="col-lg-6 col-12">
					<div class="mb-3">
						<Dropdown label="Wire Type" bind:selectedValue={recipient.bankCompanyType} items={fullRecipient.bankCompanyType} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="mb-3">
						<Dropdown label="Account Type" bind:selectedValue={recipient.bankAccountType} items={fullRecipient.bankAccountType} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="mb-3">
						<Dropdown required={recipient.bankAccountNum} label="Currency" bind:selectedValue={recipient.bankCurrency} items={fullRecipient.bankCurrency} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="mb-3">
						<Dropdown search label="Country" bind:selectedValue={recipient.bankCountry} items={countries} placeholder={_.GetLabel('Choose a country')} itemsConstructor="text:name,value:code" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankFirstName} label="First Name" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankLastName} label="Last Name" />
					</div>
				</div>
				<div class="col-lg-6 col-12">
					<div class="mb-3">
						<Input bind:value={recipient.bankAccountNum} label="Account Number" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankRoutingNum} label="Routing Number" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankSwiftBic} label="Swift" />
					</div>
				</div>
			</div>

			{#if fullRecipient.qboExists}
				<div class="row w-full! {activeComponent == 'Accounting' ? '' : 'dn'}">
					<div class="col-lg-6 col-12">
						<div class="mb-3">
							<Dropdown label="QBO Vendor" bind:selectedValue={recipient.accountingVendor} items={fullRecipient.accountingVendor} itemsConstructor="text:Value,value:ID" />
						</div>
						<div class="mb-3">
							<Dropdown label="QBO Category" bind:selectedValue={recipient.accountingCategory} items={fullRecipient.accountingCategory} itemsConstructor="text:Value,value:ID" />
						</div>
						<!-- <div class="mb-3">
							<Dropdown label="Agreement" bind:selectedValue={recipient.triggerID} items={fullRecipient.aggreementTrigger} itemsConstructor="text:Value,value:ID" />
						</div> -->
					</div>
					<!-- <div class="col-12 col-lg-6">
					</div> -->
				</div>
			{/if}
		</div>
	</svelte:component>
{/if}
