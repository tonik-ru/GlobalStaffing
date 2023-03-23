<script lang="ts">
	import { SvgIcon, Link, ToggleButton, Input, Dropdown, SectionReveal, Label, Phone, Button, Ticket, TicketsGroup, RegexMatch, Tip, ToggleSwitch } from '../../../services/elements';
	import { publicTokens, accountInformation, publicTokensConsolidated } from '../../../services/utilities/stores';
	import { permissions } from '../../../services/utilities/permissions';
	import RecipientInformation from '../RecipientInformation.svelte';
	import { PaymentsInterface } from '../services';

	export let NewProfile: any;
</script>

<div class="col-12">
	<Dropdown
		allowInitialRun
		label="Sending Coin *"
		items={[
			{ text: 'USDC', value: 'USDC' },
			{ text: 'EUR', value: 'EUR' }
		]}
		bind:selectedValue={NewProfile.toCoinCode}
	/>
</div>
<div class="col-12">
	<Input label="Destination Name *" bind:value={NewProfile.name} />
</div>
<div class="col-12">
	<Label text="API Connector *" className="m0" />
	<span class="db lh-1 fs80 text-muted mb-2">Bank withdrawal will be sent through selected API Connector</span>
	<Dropdown placeholder="Select App" required items={$PaymentsInterface.objects.withdrawalApps} itemsConstructor="text:name,value:id" bind:selectedValue={$PaymentsInterface.objects.withdrawAppID} />
</div>
