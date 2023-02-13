<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Modal, Input, Dropdown, Tabs, Phone } from '../../services/elements';
	import { createEventDispatcher, onMount } from 'svelte';
	import { Validate } from './../../services/utilities/validate';
	import { getCountries, getStates } from '../../services/misc/getCountriesStates';
	import { Recipient } from './services';

	export let open = false;
	export let title = 'New Customer';
	export let text = '';
	export let data;
	export let isClone = false;

	const dispatch = createEventDispatcher();

	let id = data ? data : -1;

	let recipient: any;
	let fullRecipient: any;
	let countries: any;
	let states: any;
	let activeComponent = 'Contact';
	let coreRecipient = new Recipient();

	onMount(async () => {
		const res: any = await coreRecipient.loadNewRecipients(id, isClone);
		fullRecipient = res[0];
		recipient = res[1];
		countries = await getCountries();
	});

	const getState = async (country: string) => {
		states = await getStates(country);
	};

	const saveRecipient = async () => {
		let valid = await Validate('newCustomer');
		if (!valid) return false;
		if (await coreRecipient.saveRecipient(recipient)) {
			open = false;
			dispatch('save');
		} else {
			alert('Error saving customer');
		}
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
				{ title: 'Accounting', name: 'Accounting', visibility: Boolean(fullRecipient.qboExists) },
			]}
			bind:activeComponent
		/>

		<div id="newCustomer">
			<div class="row w100 {activeComponent == 'Contact' ? '' : 'dn'}">
				<div class="col-12 col-lg-6">
					<div class="mb-3">
						<Input bind:value={recipient.name} required label="Name" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.emailAddress} type="email" label="Email Address" required={recipient.bankAccountNum} />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.company} label="Company or Full Name" required={recipient.bankAccountNum} />
					</div>
					<div class="mb-3">
						<Phone label="Phone" bind:fullNumber={recipient.phone} />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.ein} label="Tax ID" required={recipient.bankAccountNum} />
					</div>
				</div>
				<div class="col-12 col-lg-6">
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
								cityInputID: 'rec_city',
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
						<Input id="rec_address1" bind:value={recipient.address1} required={recipient.bankAccountNum} label="Address 1" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.address2} label="Address 2" />
					</div>
					<div class="mb-3">
						<Input id="rec_city" bind:value={recipient.city} required={recipient.bankAccountNum} label="City" />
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
						<Input id="rec_zip" bind:value={recipient.zip} required={recipient.bankAccountNum} label="Zip" />
					</div>
				</div>
			</div>

			<div class="row w100 {activeComponent == 'Banking' ? '' : 'dn'}">
				<div class="col-12 col-lg-6">
					<div class="mb-3">
						<Dropdown label="Wire Type" bind:selectedValue={recipient.bankCompanyType} items={fullRecipient.bankCompanyType} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="mb-3">
						<Dropdown label="Account Type" bind:selectedValue={recipient.bankAccountType} items={fullRecipient.bankAccountType} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="mb-3">
						<Dropdown
							required={recipient.bankAccountNum}
							label="Currency"
							bind:selectedValue={recipient.bankCurrency}
							items={fullRecipient.bankCurrency}
							itemsConstructor="text:Value,value:ID"
						/>
					</div>
					<div class="mb-3">
						<Dropdown
							search
							label="Country"
							bind:selectedValue={recipient.bankCountry}
							items={countries}
							placeholder={_.GetLabel('Choose a country')}
							itemsConstructor="text:name,value:code"
						/>
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankFirstName} label="First Name" />
					</div>
					<div class="mb-3">
						<Input bind:value={recipient.bankLastName} label="Last Name" />
					</div>
				</div>
				<div class="col-12 col-lg-6">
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
				<div class="row w100 {activeComponent == 'Accounting' ? '' : 'dn'}">
					<div class="col-12 col-lg-6">
						<div class="mb-3">
							<Dropdown
								label="Category"
								forceDefault={[{ Value: 'None', ID: 0 }]}
								bind:selectedValue={recipient.categoryID}
								items={fullRecipient.addressCategories}
								itemsConstructor="text:Value,value:ID"
							/>
						</div>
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
