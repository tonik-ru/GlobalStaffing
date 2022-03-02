<script>
	import { onMount } from 'svelte';
	import {Button, Input, SvgIcon, Dropdown, Label} from '../../../services/elements';	
	import {Billing, SettingsInterface} from '../services';

	let gateWayData;

	onMount(async()=>{
		gateWayData = $SettingsInterface.data.gateway;
	});

</script>
<div class='px-2 bg-white'>
	<div class='col-10'>
		<h5 class='my-4'>Reserve</h5>
		<div class="mb-3">
			<Input type="text" label= 'Reserve $:' value='' />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Reserve %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Days Hold:' bind:value={gateWayData.DaysHold}  />
		</div>

		<h5 class='my-4'>Charge Fees</h5>
		<div class="mb-3">
		<Input type="text" label= 'CC Local Swipe %:' bind:value={gateWayData.CreditLocalSwipeFeeCost}  />
		</div>
		<div class="mb-3">
		<Input type="text" label= 'CC Inter Swipe %:' bind:value={gateWayData.CreditInterSwipeFeeCost}  />
		</div>
		<div class="mb-3">
		<Input type="text" label= 'Debit Local Swipe %:' bind:value={gateWayData.DebitLocalSwipeFeeCost}  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Debit Inter Swipe %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Card Keyed %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Applepay Local %:' bind:value={gateWayData.ApplePayLocalFeeCost}  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Applepay Inter %:' bind:value={gateWayData.ApplePayInterFeeCost}  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Transaction $:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Min Monthly $:' bind:value={gateWayData.MinMonthlyFeeCost}  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Chargeback $:' value=''  />
		</div>
		<div class="mb-2">
			<Input type="text" label= 'Retrieval $:' value=''  />
		</div>
	</div>
</div>
<div class='bg-white'>
<hr class='my-5'>
<Button className='mb-5 mx-2'>Save Settings</Button>
</div>