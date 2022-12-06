<script type="ts">
	import _ from '../../services/utilities/languages';
	import { onMount } from 'svelte';
	import {
		SvgIcon,
		Toggle,
		TextArea,
		ToggleButton,
		Input,
		Dropdown,
		SectionReveal,
		Label,
		Phone,
		Tip,
		Button,
		ModalHandler,
		Ticket,
		TicketsGroup,
		RegexMatch,
		Boundary,
	} from '../../services/elements';
	import { isSafe } from '../../services/utilities/general';
	export let PaymentsInterface;
	export let NewRecipient;
	export let NewProfile = undefined;
	export let payments;

	export let profileEditStep = false;

	let isMounted = false;
	onMount(async () => {
		if (NewRecipient && NewRecipient.country && !NewRecipient.bankCountry) {
			NewRecipient.bankCountry = NewRecipient.country;
		}
		isMounted = true;
	});
</script>

<!-- <Boundary silent> -->
{#if isMounted}
	{#if isSafe(() => PaymentsInterface.recipient.data)}
		<div class="d-flex flex-row jc-between ai-c gap-1 mt-4">
			<span class="db fs100 t-6">Recipient's Banking Information</span>
			{#if !profileEditStep}
				{#if !PaymentsInterface.ui.editRecipientBank && (!NewProfile || (NewProfile && NewProfile.type != 5 && NewProfile.type != 55))}
					<Button text="Remove Bank Information" kind="danger round" size="xs" icon="trash-o" onClick={() => (PaymentsInterface.ui.newRecipientBank = false)} />
				{:else}
					<Button text="Clear all" kind="default round" size="xs" onClick={() => payments.clearRecipientBankFields()} />
				{/if}
			{/if}
		</div>
		<div class="row g-3 mt-1 mb-1">
			<div class="col-12">
				<Dropdown
					destroyCleanupValue=""
					allowInitialRun
					required
					items={PaymentsInterface.recipient.data.sendWyreCountries}
					placeholder="Bank Country"
					search
					flags
					label="Bank Country *"
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={NewRecipient.bankCountry}
				/>
			</div>
			<div class="col-12">
				<Input destroyCleanupValue="" label={NewRecipient.bankCountry == 'US' ? 'Account Number *' : 'Account Number/IBAN *'} required bind:value={NewRecipient.bankAccountNum} />
			</div>
			{#if NewRecipient.bankCountry == 'US' || !NewRecipient.bankCountry}
				<div class="col-12">
					<Input destroyCleanupValue="" label="Routing {!NewRecipient.bankSwiftBic ? '*' : ''}" required={!NewRecipient.bankSwiftBic} bind:value={NewRecipient.bankRoutingNum} />
				</div>
			{/if}
			{#if NewRecipient.bankCountry != 'US' || !NewRecipient.bankCountry}
				<div class="col-12">
					<Input destroyCleanupValue="" label="BIC/Swift {!NewRecipient.bankRoutingNum ? '*' : ''}" required={!NewRecipient.bankRoutingNum} bind:value={NewRecipient.bankSwiftBic} />
				</div>
			{/if}
			<div class="col-12">
				<Dropdown
					destroyCleanupValue=""
					required
					label="Destination Currency *"
					items={PaymentsInterface.recipient.data.bankCurrency.filter((i) => i.ID)}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={NewRecipient.bankCurrency}
				/>
			</div>
			<div class="col-12">
				<Dropdown
					destroyCleanupValue="0"
					required
					label="Wire Type *"
					items={PaymentsInterface.recipient.data.bankCompanyType}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={NewRecipient.bankCompanyType}
				/>
			</div>
			<div class="col-12">
				<Dropdown
					destroyCleanupValue="0"
					required
					label="Account Type *"
					items={PaymentsInterface.recipient.data.bankAccountType}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={NewRecipient.bankAccountType}
				/>
			</div>

			<div class="col-12">
				<Input destroyCleanupValue="" label="First Name *" required bind:value={NewRecipient.bankFirstName} />
			</div>
			<div class="col-12">
				<Input destroyCleanupValue="" label="Last Name *" required bind:value={NewRecipient.bankLastName} />
			</div>
		</div>
	{/if}
{/if}
<!-- </Boundary> -->
