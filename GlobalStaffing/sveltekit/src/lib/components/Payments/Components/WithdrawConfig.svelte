<script lang="ts">
	import { Input, Dropdown, Label } from '$lib/services/elements';
	import { PaymentsInterface, NewProfile, Payments } from '../services';

	const _Payments = new Payments();
	const handleAppSelect = async () => {
		await _Payments.getSelectedAppDetails($PaymentsInterface.objects.withdrawAppID);
		await _Payments.withdrawHandleProfile($PaymentsInterface.objects.withdrawAppID);
	};
</script>

<div class="col-12">
	<Label text="Bank Connector *" className="m0" />
	<!-- <span class="db lh-1 fs80 text-muted mb-2">Bank withdrawal will be sent through selected API Connector</span> -->
	<Dropdown
		placeholder="Select Linked Bank Account"
		required
		items={$PaymentsInterface.objects.withdrawalApps}
		itemsConstructor="text:name,value:id"
		bind:selectedValue={$PaymentsInterface.objects.withdrawAppID}
		on:select={handleAppSelect}
	/>
</div>

{#if $PaymentsInterface.objects.withdrawAppID && $PaymentsInterface.objects.selectedApp}
	<div class="col-12">
		<Label text="Bank Details" className="m0" />
		<span>
			{$PaymentsInterface.objects.selectedApp.bankName}
		</span>
	</div>
{/if}

<div class="col-12">
	<Dropdown
		allowInitialRun
		label="Currency *"
		items={[
			{ text: 'USDC', value: 'USDC' },
			{ text: 'EUR', value: 'EUR' }
		]}
		bind:selectedValue={$NewProfile.toCoinCode}
	/>
</div>
<!-- <div class="col-12">
	<Input label="Destination Name *" bind:value={$NewProfile.name} />
</div> -->
