<script>
	import {Button, Input, SvgIcon, Dropdown, Label} from '../../../services/elements';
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
			<Input type="text" label= 'Days Hold:' value=''  />
		</div>

		<h5 class='my-4'>Charge Fees</h5>
		<div class="mb-3">
		<Input type="text" label= 'CC Local Swipe %:' value=''  />
		</div>
		<div class="mb-3">
		<Input type="text" label= 'CC Inter Swipe %:' value=''  />
		</div>
		<div class="mb-3">
		<Input type="text" label= 'Debit Local Swipe %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Debit Inter Swipe %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Card Keyed %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Applepay Local %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Applepay Inter %:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Transaction $:' value=''  />
		</div>
		<div class="mb-3">
			<Input type="text" label= 'Min Monthly $:' value=''  />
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