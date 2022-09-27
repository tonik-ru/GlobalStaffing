<script lang="ts">
	import { SvgIcon, Link, ToggleButton, Input, Dropdown, SectionReveal, Label, Phone, Button, Ticket, TicketsGroup, RegexMatch, Boundary, Tip, ToggleSwitch } from '../../../services/elements';
	import { publicTokens, accountInformation, publicTokensConsolidated, menus } from '../../../services/utilities/stores';
	import { permissions } from '../../../services/utilities/permissions';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { destinationTypes, profileSegments } from '../../../services/misc/types';

	export let PaymentsInterface;
	export let NewProfile;
	export let NewRecipient;
	export let payments;
</script>

{#if NewProfile.segment == profileSegments.Bank}
	<div class="col-12">
		<Dropdown label="Sending Coin *" items={[{ text: 'USDC', value: 'USDC' }]} bind:selectedValue={NewProfile.toCoinCode} />
	</div>

	<div class="col-12">
		<Input label="Destination Name" bind:value={NewProfile.name} />
	</div>

	{#if !PaymentsInterface.ui.profileSetRecipientUpdate}
		<div class="col-12">
			<Label text="Recipient's bank information" />
			<span class="db t-6">{PaymentsInterface.recipient.data.recipients[0].bankFirstName} {PaymentsInterface.recipient.data.recipients[0].bankLastName}</span>
			<span class="db t-6 fs90 lh-sm">Account Number: {PaymentsInterface.recipient.data.recipients[0].bankAccountNum}</span>
			{#if PaymentsInterface.recipient.data.recipients[0].bankRoutingNum}
				<span class="db fs85 lh-sm">Routing: {PaymentsInterface.recipient.data.recipients[0].bankRoutingNum}</span>
			{/if}
			{#if PaymentsInterface.recipient.data.recipients[0].bankSwiftBic}
				<span class="db fs85 lh-sm">BIC/Swift: {PaymentsInterface.recipient.data.recipients[0].bankSwiftBic}</span>
			{/if}
			<span class="db fs85 lh-sm">Currency: {PaymentsInterface.recipient.data.recipients[0].bankCurrency}</span>
			<span class="db fs85 lh-sm">Country: {PaymentsInterface.recipient.data.recipients[0].bankCountry}</span>
			{#if $permissions.recipients}
				<Link text="Edit Bank Information" className="mt-2 dib" iconSize={16} icon="pencil-square-o" onClick={() => payments.recipientEdit(PaymentsInterface.recipient.id, true)} />
			{/if}
		</div>
	{:else}
		<RecipientInformation profileEditStep bind:PaymentsInterface bind:NewRecipient bind:payments />
	{/if}

	{#if NewProfile.type == destinationTypes.Withdraw && PaymentsInterface.objects.withdrawalApps.length > 1}
		<div class="col-12">
			<Label text="API Connector *" className="m0" />
			<span class="db lh-1 fs80 text-muted mb-2">{NewProfile.segment == 3 ? 'Bank withdrawal' : 'Wire transfer'} will be sent through selected API Connector</span>
			<Dropdown
				placeholder="Select App"
				required
				items={PaymentsInterface.objects.withdrawalApps}
				itemsConstructor="text:name,value:id"
				bind:selectedValue={PaymentsInterface.objects.withdrawAppID} />
		</div>
	{/if}
{:else}{/if}
