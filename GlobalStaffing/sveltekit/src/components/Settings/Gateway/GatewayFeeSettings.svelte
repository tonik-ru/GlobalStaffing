<script>
	import {Button, Input} from '../../../services/elements';	
	import {Billing, SettingsInterface} from '../services';

	const coreSettings = new Billing;

</script>

{#if $SettingsInterface.data.gateway}
	<div class='px-2 bg-white'>
		<div class='col-10'>
			<h5 class='my-4'>Reserve</h5>
			<div class="mb-3">
				<Input type="number" label= 'Reserve $:' bind:value={$SettingsInterface.data.gateway.MinReserveD} />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Reserve %:' bind:value={$SettingsInterface.data.gateway.MinReserveP}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Days Hold:' bind:value={$SettingsInterface.data.gateway.DaysHold}  />
			</div>

			<h5 class='my-4'>Charge Fees</h5>
			<div class="mb-3">
			<Input type="number" label= 'CC Local Swipe %:' bind:value={$SettingsInterface.data.gateway.CreditLocalSwipeFee}  />
			</div>
			<div class="mb-3">
			<Input type="number" label= 'CC Inter Swipe %:' bind:value={$SettingsInterface.data.gateway.CreditInterSwipeFee}  />
			</div>
			<div class="mb-3">
			<Input type="number" label= 'Debit Local Swipe %:' bind:value={$SettingsInterface.data.gateway.DebitLocalSwipeFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Debit Inter Swipe %:' bind:value={$SettingsInterface.data.gateway.DebitInterSwiteFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Card Keyed %:' bind:value={$SettingsInterface.data.gateway.CardKeyedFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Applepay Local %:' bind:value={$SettingsInterface.data.gateway.ApplePayLocalFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Applepay Inter %:' bind:value={$SettingsInterface.data.gateway.ApplePayInterFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Transaction $:' bind:value={$SettingsInterface.data.gateway.TransactionFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Min Monthly $:' bind:value={$SettingsInterface.data.gateway.MinMonthlyFee}  />
			</div>
			<div class="mb-3">
				<Input type="number" label= 'Chargeback $:' bind:value={$SettingsInterface.data.gateway.ChargeBackFee}/>
			</div>
			<div class="mb-2">
				<Input type="number" label= 'Retrieval $:' bind:value={$SettingsInterface.data.gateway.RetrievalFee}  />
			</div>
		</div>
	</div>

	<div class='bg-white'>
		<hr class='my-5'>
		<Button className='mb-5 mx-2' onClick={()=> coreSettings.saveMerchantSettings()}>Save Settings</Button>
	</div>
{/if}