<script lang="ts">
	import { Link, Input, Dropdown, Label, Button, Image, ToggleSwitch, Note } from '$lib/services/elements';
	import { eDestinationTypes, eProfileSegments, eBankAccountType } from '$lib/services/misc/types';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { PaymentsInterface, NewProfile, Payments, eSpritzUI } from '../services';
	import SpritzAppDestination from './SpritzAppDestination.svelte';
	import { device } from '$lib/services/utilities/general';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';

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


{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.CreateApp}
	<div class="row g-4">
		<div class="col-12">
			<Input required label="Your email address *" pattern={Regex.Email()} bind:value={$PaymentsInterface.spritz.spritzConstructor.accountEmail} on:enterKey={() => payments.navigate(true)} />
		</div>
		<div class="col-12">
			<ToggleSwitch label="Link Existing Account" bind:checked={$PaymentsInterface.spritz.spritzConstructor.linkExisting} subText="For existing Spritz users to connect their accounts" />
		</div>
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectApp || $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectProfile}
	<SpritzAppDestination bind:spritzData={$PaymentsInterface.spritz.spritzApps} {payments} />
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount || $PaymentsInterface.spritz.ui.step === eSpritzUI.EditProfile}
	{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount}
		<div class="d-flex ai-c jc-c mb-4">
			<div class="d-flex flex-column gap-2 ai-c jc-c">
				<Image maxWidth={30} maxHeight={30} src={$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value2} />
				<span class="t-6 fs90 lh-1">{$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value}</span>
			</div>
		</div>
	{/if}
	<div class="row g-4">
		{#if $PaymentsInterface.spritz.ui.step === eSpritzUI.SpritzEnterAccount}
			<div class="col-12">
				<Input
					label="Add your {$PaymentsInterface.spritz.spritzConstructor.institutionSelected.Value} account *"
					required
					bind:value={$PaymentsInterface.spritz.spritzConstructor.toAddress}
					onInput={() => payments.spritzDestinationName()}
					on:enterKey={() => payments.navigate(true)}
					placeholder="Enter account number"
				/>
			</div>
		{/if}
		<div class="col-12">
			<Input required label="Destination name" bind:value={$PaymentsInterface.spritz.spritzConstructor.destinationName} on:enterKey={() => payments.navigate(true)} placeholder="Recipient's destination name..." />
		</div>
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.SelectSpritzPayType}
	{#if !$PaymentsInterface.spritz.ui.newBillAccount}
		{#if $PaymentsInterface.spritz.spritzConstructor.billAccounts.length}
			No Existing Bill Accounts Found
		{:else}
			No Existing Bill Accounts Found
		{/if}
	{:else}
		<div class="row g-4">
			<div class="col-12">
				<div class="d-flex ai-c jc-between">
					<Label text="Select bill type *" />
					<!-- {#if $device.desktop}
						<Link text="Enter Banking Information" icon="bank" className="fs85 t-6" iconSize={14} onClick={() => payments.spritzBankMode()} />
					{/if} -->
				</div>
				<Dropdown
					placeholder="Bill type"
					items={$PaymentsInterface.spritz.spritzConstructor.billTypes}
					bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.billTypeID}
					bind:selectedValue2={$PaymentsInterface.spritz.spritzConstructor.billTypeName}
					itemsConstructor="text:Value,value:ID,value2:Value"
				/>
			</div>
			<!-- <div class="col-12">
				<Label text="Or enter banking information manually" />
			</div> -->
			{#if $PaymentsInterface.spritz.spritzConstructor.billTypeName}
				<div class="col-12">
					<Label text="Search for your bill provider *" />
					<div class="d-flex gap-2">
						<Input required bind:value={$PaymentsInterface.spritz.spritzConstructor.searchPhrase} on:enterKey={() => payments.spritzInstitutionsSearch()} placeholder="Search..." />
						<Button text="Search" className="btn-w2" kind="default" icon="search-find" onClick={() => payments.spritzInstitutionsSearch()} />
					</div>
				</div>
			{/if}

			{#if $PaymentsInterface.spritz.spritzConstructor.institutions.length}
				<div class="col-12">
					<Dropdown
						required
						label="Select a provider *"
						placeholder="Select a provider"
						icon
						search
						items={$PaymentsInterface.spritz.spritzConstructor.institutions}
						bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.institutiontID}
						itemsConstructor="text:Value,value:ID,icon:Value2"
					/>
				</div>
			{:else if !$PaymentsInterface.spritz.spritzConstructor.institutions.length && $PaymentsInterface.spritz.spritzConstructor.searchedPhrase}
				<span class="t-6 fs110 mfs90 {!$device.desktop ? 'bg-lightgrey px-3 py-2 br-100' : ''}"
					>We couldn’t find a bill provider matching your search <span class="t-i">"{$PaymentsInterface.spritz.spritzConstructor.searchedPhrase}"</span></span
				>
			{/if}

			<div class="col-12">
				<div class="d-flex bt-1 flex-column mt-2">
					<Label text="Or enter a custom banking information" className="mt-3" />
					<Link text="Enter Banking Information" icon="bank" className="fs90 t-6" iconSize={16} onClick={() => payments.spritzBankMode()} />
				</div>
			</div>
		</div>
	{/if}
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.EnterBankingInformation}
	<div class="row g-4">
		<div class="col-12">
			<Input label="Account number" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.accountNumber} />
		</div>

		<div class="col-12">
			<Input label="ACH routing number" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.routingNumber} />
		</div>

		<div class="col-12">
			<Dropdown
				required
				label="Account type *"
				placeholder="Select a type"
				items={[
					{ text: 'Checking', value: eBankAccountType.Checking },
					{ text: 'Saving', value: eBankAccountType.Saving }
				]}
				bind:selectedValue={$PaymentsInterface.spritz.spritzConstructor.bankInformation.subType}
				itemsConstructor="text:Value,value:ID,icon:Value2"
			/>
		</div>
		<div class="col-12">
			<Input label="Account holder name" bind:value={$PaymentsInterface.spritz.spritzConstructor.bankInformation.holder} />
		</div>
	</div>
{:else if $PaymentsInterface.spritz.ui.step === eSpritzUI.LinkAccountEnterCode}
	<div class="row g-3">
		<div class="col-12">
			<Note kind="info" customIcon="envelope-o" className="t-6" text="OTP code has been sent to {$PaymentsInterface.spritz.spritzConstructor.accountEmail ?? 'your email address.'}" />
		</div>
		<div class="col-12">
			<Input label="Verification code" required bind:value={$PaymentsInterface.spritz.spritzConstructor.linkExistingCode} placeholder="Enter your OTP code..." />
		</div>
	</div>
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
