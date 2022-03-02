<script>
	import { onMount } from 'svelte';
	import { getCountries, getStates } from '../../../../src/services/misc/getCountriesStates';
	import {Button, Input, Dropdown, Label, ModalHandler} from '../../../services/elements';
	
	let clipboard = true;
	let openModal = false;
	let countries;
	let country='';
	let states;
	let years =[
		{text:'Year', value:'null'},
		{text:'2022', value:'2022'},
		{text:'2023', value:'2023'},
		{text:'2024', value:'2024'},	
		{text:'2025', value:'2025'},
		{text:'2026', value:'2026'},
		{text:'2027', value:'2027'},
		{text:'2028', value:'2028'},
		{text:'2029', value:'2029'},
		{text:'2030', value:'2030'},
		{text:'2031', value:'2031'},
		{text:'2032', value:'2032'},];
	let months=[
				{text: "Month", value: null, },
				{text: "1", value: "1", },
				{text: "2", value: "2",},
				{text: "3", value: "3",},
				{text: "4", value: "4",},
				{text: "5", value: "5",},
				{text: "6", value: "6",},
				{text: "7", value: "7",},
				{text: "8", value: "8",},
				{text: "9", value: "9",},
				{text: "10", value: "10",},
				{text: "12", value: "11",},
				{text: "12", value: "12",}
			];
	
	onMount(async() => {
		countries = await getCountries();		
	});
	const requestStates = async (country) => {
		states = await getStates(country);
	}

</script>

<div class="bg-white">
	<h5 class='my-4'>API Information</h5>
	
	<div class="col-6">
		<div class="mb-3 d-flex">
			<Input type="text" label={'API Key:'} disabled value='' className='col-10'/>
			<div class='btn bg-light bg-gradient mt-4 mb-1 px-1'>
				<Button icon="clipboard" size="xs" kind="default" className={clipboard ? "opacity-1" : "opacity-0"} />
			</div>
		</div>
		<div class="mb-3 d-flex">
		  <Input type="text" label={"Secret Key:"} disabled value='' className='col-10'/>
		  <div class='btn bg-light bg-gradient mt-4 mb-1 px-1'>
		  	<!-- <SvgIcon icon="files" size="xxxs"/> -->
			  <Button icon="clipboard" size="xs" kind="default" className={clipboard ? "opacity-1" : "opacity-0"} />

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
		<Button onClick={()=>openModal=true}>Add New Card</Button>
	</div>
</div>
{#if openModal}
<ModalHandler title="Add New Card" type="Modal" actionText={'Confirm'} bind:open={openModal} >
	<div class="row mb-3">
		<div class="col-3 mt-2">
		  <Label text="Credit Card:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value='' placeholder='Card Number'/>
		</div>
	</div>
	<div class="row mb-3">
		<div class="col-3 mt-2">
		  <Label text="Expiration Date:" className="align-middle" />
		</div>
		<div class="col d-flex">
			<Dropdown
			items={months}
			/>
			<Dropdown
			items={years}
			/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="CVV:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value='' placeholder='cvv'/>
		</div>
	</div>
	<div class="d-flex justify-content-center">
		<hr class="flex-grow-1">
		<h6 class="mt-2">Cardholder Information</h6>
		<hr class='flex-grow-1'>
	</div>
	<div class="row mb-3">
		<div class="col-3 mt-2">
		  <Label text="Country:" className="align-middle" />
		</div>
		<div class="col">
			<Dropdown
			search
			items={countries}
			flags 
			placeholder="Choose Country" 
			itemsConstructor="text:name,value:code"
			bind:selectedValue={country}
			on:select={()=>requestStates(country)}
			/>			
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="First Name:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="Last Name:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="Address 1:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="Address 2:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="City:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="State:" className="align-middle" />
		</div>
		<div class="col">
			<Dropdown
			itemsConstructor="text:Value,value:ID"
			items={states}
			/>			
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="Postal Code:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
	<div class="row mb-4">
		<div class="col-3 mt-2">
		  <Label text="Phone:" className="align-middle" />
		</div>
		<div class="col">
		  <Input type="text" value=''/>
		</div>
	</div>
</ModalHandler>
{/if}


