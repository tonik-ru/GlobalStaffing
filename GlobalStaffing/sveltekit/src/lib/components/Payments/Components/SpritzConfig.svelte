<script lang="ts">
	import { Link, Input, Dropdown, Label, Button } from '$lib/services/elements';
	import { eDestinationTypes, eProfileSegments } from '$lib/services/misc/types';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { PaymentsInterface, NewProfile, Payments, SpritzApp, eSpritzUI } from '../services';
	import SpritzAppDestination from './SpritzAppDestination.svelte';

	let payments = new Payments();
	export let NewRecipient: iAddress = {} as iAddress;

	// onMount(async () => {
	// 	handleSprizConstructUI();
	// });

	// const handleSprizConstructUI = () => {
	// 	if (!$SpritzApp.spritzConstructor.institutiontID) {
	// 		$PaymentsInterface.ui.wizardActionText = 'Search';
	// 	} else {
	// 		$PaymentsInterface.ui.wizardActionText = 'Continue';
	// 	}
	// };
</script>

<!-- 
<div class="col-12">
	<Dropdown label="Spritz Application *" items={$PaymentsInterface.objects.spritzApps} itemsConstructor="text:_providerSpritzDataEmail,value:_providerSpritzDataID" />
</div> -->
{#if $SpritzApp.ui.step === eSpritzUI.CreateApp}
	<div class="row g-4">
		<div class="col-12">
			<Input required label="Your Email Address *" pattern={Regex.Email(true)} bind:value={$SpritzApp.spritzConstructor.accountEmail} on:enterKey={() => payments.navigate(true)} />
		</div>
	</div>
{:else if $SpritzApp.ui.step === eSpritzUI.SelectApp || $SpritzApp.ui.step === eSpritzUI.SelectProfile}
	<SpritzAppDestination bind:spritzData={$SpritzApp.spritzApps} {payments} />
{:else if $SpritzApp.ui.step === eSpritzUI.SelectSpritzPayType}
	{#if !$SpritzApp.ui.newBillAccount}
		{#if $SpritzApp.spritzConstructor.billAccounts.length}
			as
		{:else}
			No Existing Bill Accounts Found
		{/if}
	{:else}
		<div class="row g-4">
			<div class="col-12">
				<Dropdown
					label="Bill Type *"
					placeholder="Select Bill Type"
					items={$SpritzApp.spritzConstructor.billTypes}
					bind:selectedValue={$SpritzApp.spritzConstructor.billTypeID}
					bind:selectedValue2={$SpritzApp.spritzConstructor.billTypeName}
					itemsConstructor="text:Value,value:ID,value2:Value"
				/>
			</div>
			{#if $SpritzApp.spritzConstructor.billTypeName}
				<div class="col-12">
					<Label text="Search For Your {$SpritzApp.spritzConstructor.billTypeName !== 'Unknown' ? $SpritzApp.spritzConstructor.billTypeName : ''} Provider *" />
					<div class="d-flex gap-2">
						<Input required bind:value={$SpritzApp.spritzConstructor.searchPhrase} on:enterKey={() => payments.spritzInstitutionsSearch()} placeholder="Search..." />
						<Button text="Search" className="btn-w2" kind="default" icon="search-find" onClick={() => payments.spritzInstitutionsSearch()} />
					</div>
				</div>
			{/if}

			{#if $SpritzApp.spritzConstructor.institutions.length}
				<div class="col-12">
					<Dropdown
						required
						label="Select a Provider *"
						placeholder="Select a Provider"
						items={$SpritzApp.spritzConstructor.institutions}
						bind:selectedValue={$SpritzApp.spritzConstructor.institutiontID}
						itemsConstructor="text:Value,value:ID"
					/>
				</div>
			{/if}
		</div>
	{/if}
{/if}

<!-- {#if $NewProfile.segment == eProfileSegments.Bank}
	<div class="col-12">
		<Dropdown label="Sending Coin *" items={[{ text: 'USDC', value: 'USDC' }]} bind:selectedValue={$NewProfile.toCoinCode} />
	</div>

	<div class="col-12">
		<Input label="Destination Name" bind:value={$NewProfile.name} />
	</div>

	{#if !$PaymentsInterface.ui.profileSetRecipientUpdate}
		<div class="col-12">
			<Label text="Recipient's bank information" />
			<span class="db t-6">{$PaymentsInterface.recipient.data.recipients[0].bankFirstName} {$PaymentsInterface.recipient.data.recipients[0].bankLastName}</span>
			<span class="db t-6 fs90 lh-sm">Account Number: {$PaymentsInterface.recipient.data.recipients[0].bankAccountNum}</span>
			{#if $PaymentsInterface.recipient.data.recipients[0].bankRoutingNum}
				<span class="db fs85 lh-sm">Routing: {$PaymentsInterface.recipient.data.recipients[0].bankRoutingNum}</span>
			{/if}
			{#if $PaymentsInterface.recipient.data.recipients[0].bankSwiftBic}
				<span class="db fs85 lh-sm">BIC/Swift: {$PaymentsInterface.recipient.data.recipients[0].bankSwiftBic}</span>
			{/if}
			<span class="db fs85 lh-sm">Currency: {$PaymentsInterface.recipient.data.recipients[0].bankCurrency}</span>
			<span class="db fs85 lh-sm">Country: {$PaymentsInterface.recipient.data.recipients[0].bankCountry}</span>
			{#if $permissions.recipients}
				<Link text="Edit Bank Information" className="mt-2 dib" iconSize={16} icon="pencil-square-o" onClick={() => payments.recipientEdit($PaymentsInterface.recipient.id, true)} />
			{/if}
		</div>
	{:else}
		<RecipientInformation profileEditStep bind:NewRecipient bind:payments />
	{/if}

	{#if ($NewProfile.type == eDestinationTypes.Withdraw || $NewProfile.type == eDestinationTypes.Wire) && $PaymentsInterface.objects.wireApps.length > 1}
		<div class="col-12">
			<Label text="API Connector *" className="m0" />
			<span class="db lh-1 fs80 text-muted mb-2">{$NewProfile.segment == 3 ? 'Bank withdrawal' : 'Wire transfer'} will be sent through selected API Connector</span>
			<Dropdown placeholder="Select App" required items={$PaymentsInterface.objects.wireApps} itemsConstructor="text:name,value:id" bind:selectedValue={$PaymentsInterface.objects.withdrawAppID} />
		</div>
	{/if}
{/if} -->
