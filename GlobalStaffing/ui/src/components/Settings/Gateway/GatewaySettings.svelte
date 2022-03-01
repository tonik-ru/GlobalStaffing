<script>
	import {Button, Input, SvgIcon, Dropdown, Label} from '../../../services/elements';
	let clipboard = true;

</script>

<div class="bg-white">
	<h5 class='my-4'>API Information</h5>
	
	<div class="col-6">
		<div class="mb-3 d-flex">
			<Input type="text" label={'API Key:'} disabled value='' className='col-10'/>
			<div class='btn bg-light bg-gradient mt-4 mb-1 px-1'>
				<SvgIcon icon="files" size="xxxs"/>
			</div>
		</div>
		<div class="mb-3 d-flex">
		  <Input type="text" label={"Secret Key:"} disabled value='' className='col-10'/>
		  <div class='btn bg-light bg-gradient mt-4 mb-1 px-1'>
		  	<!-- <SvgIcon icon="files" size="xxxs"/> -->
			  <Button icon="clipboard" size="s" kind="default" className={clipboard ? "opacity-1" : "opacity-0"} />

		  </div>
		</div>
		<Button>Generate New</Button>
	</div>

	<h5 class='my-4'>Billing  Information</h5>
	<div class="col-6 col-md-10">
		<Dropdown
		label="Refunds:"
		className="mb-3"
		items={[
					{text: "Active", value: "1", },
			{text: "Locked", value: "2", },
			{text: "View Only", value: "3",}
		]}
		/>
		<Dropdown
		label="Transaction Fees:"
		className="mb-3"
		items={[
					{text: "Active", value: "1", },
			{text: "Locked", value: "2", },
			{text: "View Only", value: "3",}
		]}
		/>
		<Dropdown
		label="Chargeback:"
		className="mb-4"
		items={[
					{text: "Active", value: "1", },
			{text: "Locked", value: "2", },
			{text: "View Only", value: "3",}
		]}
		/>
		<h5 class="my-4">Payment Method</h5>
		<Label text="Credit Card"/>
		<Label text="Not Setup" className='mb-4'/>
		<Button>Add New Card</Button>
	</div>
</div>
