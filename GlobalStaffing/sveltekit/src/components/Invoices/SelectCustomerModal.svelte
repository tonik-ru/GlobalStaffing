<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Modal, Ticket, Button } from '../../services/elements';
	import { createEventDispatcher } from 'svelte';
	import { Recipient } from './services';
	import { onMount } from 'svelte';

	export let open = false;
	export let title = 'Link Recipient to Company';
	export let text = "Here is a list of public companies we found based on your selected recipient's name and postal code. Please select for the list or add a new one.";
	export let data: any;

	let selectedCompany = '';
	let coreRecipient: any = new Recipient();
	const dispatch = createEventDispatcher();

	onMount(async () => {
		if (!data.companies.filter((i: any) => i.company).length) {
			open = false;
		}
	});

	const newRecipient = () => {
		dispatch('newRecipient');
	};

	let ticketValue = '';
	const handleTicket = (event: any) => {
		ticketValue = event.detail.selectedValue;
	};

	const saveRecipient = async () => {
		let recipient = data.recipient;
		recipient['status'] = 3;
		recipient['linkedCustomerID'] = ticketValue;
		if (coreRecipient.saveRecipient(recipient)) {
			open = false;
			dispatch('save');
		} else {
			alert('Error saving customer');
		}
	};

	const getFilteredCompanies = () => {
		return data.companies.filter((i: any) => i.company);
	}
	//selectedCompany = company["id"]
</script>

{#if open}
	<svelte:component this={Modal} bind:open {title} width={850} kind="form" {text} on:close={() => dispatch('close')} on:submit={() => saveRecipient()}>
		<div class="d-flex w100 ai-c mb-3">
			<label for="" class="form-label mb0 flex-1">List of Public Companies</label>
			<!-- <Button kind="primary" icon="add-plus" text="Add New" size="md" onClick={()=> newRecipient()} /> -->
		</div>
		<div class="row">
			{#each getFilteredCompanies() as company}
				<div class={data.companies.length > 1 ? 'col-12 col-md-6' : 'col-12'}>
					<Ticket title={company['company']} className="mb-3" value={company['id']} selectable group="a1" on:select={handleTicket}>
						<span class="db">{company['address1']}</span>
						<span class="db">{company['city']}</span>
						<span class="db">{company['zip']}, {company['state']}, {company['country']}</span>
					</Ticket>
				</div>
			{/each}
		</div>
	</svelte:component>
{/if}
