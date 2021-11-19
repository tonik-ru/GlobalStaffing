<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {Button, Input, Dropdown, Checkbox, Steps} from './../../services/elements'
	import {getCountries, getStates} from '../../services/misc/getCountriesStates'
	import { createEventDispatcher, onMount } from 'svelte';

	const dispatch = createEventDispatcher();

	export let data = undefined;

	let modalOpen = false;
	let modalProps;
	let modalComponent;
	let modalData = [];

	let kycObj;
	let passObj = {};
	let kycData = data && data.data ? data.data : undefined;

	let countries;
	let states;

	onMount(async()=> {
		countries = await getCountries();
	})

	const requestStates = async (country) => {
		states = await getStates();
	}

	//KYC fields
	//end KYC fields

	let activeStep = "";

	const userLogin = async (object?) => {
		
		const response = await fetch.POSTJSON("usersLogin", passObj);
		if (response.ok) {
			kycObj = await response.json();
			if (kycObj.data) {
				kycData = kycObj.data;
			}

			console.log(kycObj);
		} else {
			modalData = await response.json();
			import('../modals/Error.svelte').then(res => {
				modalComponent = res.default;
				modalOpen = true;
			});
		}
	}

	const wizardStep = async (step) => {
		if (step == 1) {
			activeStep = "information";
		}
	}
	wizardStep(1);

	const submitUserKYC = async () => {
		userLogin();
		//wizardStep(2)
	}

	 //OPEN TERMS FIRST STEP

	/*
	accountPurpose: ""
address1: ""
address2: ""
applicantID: "5fc52e615584b5345b46168e"
approveDate: "1900-01-06T00:00:00"
bankAccounType: 0
bankAccountNum: ""
bankNotes: ""
bankRoutingNum: ""
beneficialOwners: ['']
businessAccountType: 0
businessDate: "0001-01-01T00:00:00"
city: ""
companyType: 0
countryCode: ""
createDate: "2020-05-18T15:01:22.77"
customerID: 0
customerName: "NFB"
depositNumber: 0
depositVolume: 0
dob: "0001-01-01T00:00:00"
documents: []
electronicSignature1: ""
electronicSignature2: ""
emailAddress: "osnejc@gmail.com"
emailVerified: 1
firstName: "Nate"
grossIncome: 0
id: 5
incomeSource: 0
kycMode: "user"
lastName: "F"
legalName: ""
mobile: "40657644"
mobileCountryCode: "SI"
mobileVerified: 1
newssn: null
occupation: ""
operatingAddress: ""
postalCode: ""
publicBusiness: 0
rejectDate: "1900-01-06T00:00:00"
rejectMessage: "Application contains following error(s)"
rejectRequest: "4,5"
ssn: ""
state: ""
sumSubFlow: "basic-kyc"
sumSubToken: "_act-02efd23a-5425-404d-a8cf-e62e2414a856"
sumSubURL: "https://test-api.sumsub.com"
taxID: ""
userID: 37
website: ""
whiteListRules: []
withdrawNumber: 0
withdrawVolume: 0
	*/

let documents = [];
const handleFile = async (target) => {
	//let data = await new FormData()
	//data.append('file', target.target.files[0]);
	//data.append('type', target.target.id);
	documents.push(target)
	console.log(documents);
	
	//const upload = await fetch.POSTFILE("SaveKYCdoc",data);
	//console.log(upload);
}

</script>

<!-- ##################### -->

<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">

	<h2>Account Verification</h2>
	<span>kycReason</span>

	<Steps
		className="mb-4 mt-5"
		steps={[
			{step: 'information', name: _.GetLabel("Information")}, 
			{step: 'identity', name: _.GetLabel("Identity")},
		]}
		bind:activeStep
	/>

	<div class="_kyc d-flex flex-column p30 align-content-center align-items-start w100 bg-white b-r shadow-normal">
			{#if kycData && activeStep == "information"}
				<div class="w100">

				<h6 class="mb-4">User Information</h6>
				<div class="row g-3">
					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("First Name")} size="lg" bind:value={kycData.firstName} />
					</div>
					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("Last Name")} size="lg" bind:value={kycData.lastName} />
					</div>

					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("Mobile Phone")} size="lg" bind:value={kycData.mobile} />
					</div>
					<div class="col-12 col-md-6">
						<Input required type="email" label={_.GetLabel("Email Address")} size="lg" bind:value={kycData.emailAddress} />
					</div>

					<div class="col-12 col-md-6">
						<Input required type="date" label="Date of Birth" size="lg" bind:value={kycData.dob} />
					</div>
					<div class="col-12 col-md-6">
						<Input label="Occupation" size="lg" bind:value={kycData.occupation} />
					</div>

					<div class="col-12 col-md-4">
						<Input label="Social Security Number" size="lg" bind:value={kycData.ssn} />
					</div>
					<div class="col-12 col-md-4">
						<Input label="Gross Income" size="lg" bind:value={kycData.grossIncome} />
					</div>
					<div class="col-12 col-md-4">
						<Dropdown label="Source of Income" size="lg" placeholder="Choose" items={[
							{text: "Salary/Earnings", value: 1},
							{text: "Personal Savings", value: 2},
							{text: "Pensions", value: 3},
							{text: "Inheritance", value: 4},
							{text: "Investment", value: 5},
							{text: "Other", value: 6}
							]} />
					</div>
				</div>

				<h6 class="mb-4 mt-5">Address Information</h6>
				<div class="row g-3">
					<div class="col-12">
						<Dropdown required label={_.GetLabel("Country")} items={countries} search flags placeholder="Choose Country" itemsConstructor="text:name,value:code" bind:selectedValue={kycData.countryCode} on:select={()=>requestStates(kycData.countryCode)} />
					</div>
					<div class="col-12">
						<Input required label={_.GetLabel("Address 1")} size="lg" bind:value={kycData.address1} />
					</div>

					<div class="col-12">
						<Input required label={_.GetLabel("Address 2")} size="lg" bind:value={kycData.address2}/>
					</div>
					<div class="col-12">
						<Input required label={_.GetLabel("City")} bind:value={kycData.city} />
					</div>

					<div class="col-12">
						<Dropdown required label={_.GetLabel("State")} items={states} bind:selectedValue={kycData.state} itemsConstructor="text:Value,value:ID" />
					</div>
					<div class="col-12">
						<Input required label={_.GetLabel("Zip")} bind:value={kycData.postalCode} />
					</div>
				</div>


	<input type="file" id="bankStatements" on:change={handleFile} multiple />

				<h6 class="mb-4 mt-5">Bank Connection</h6>

				<span class="t-6 mb-0 fs90">Option 1:</span>
				<p class="fs110 t-6 mb-4">Enter banking information manually</p>
				<div class="row mb-4 g-3">
					<div class="col-12 col-md-6">
						<Input label={_.GetLabel("Routing #")} size="lg" bind:value={kycData.bankRoutingNum} />
					</div>
					<div class="col-12 col-md-6">
						<Input label={_.GetLabel("Account #")} size="lg" bind:value={kycData.bankAccountNum} />
					</div>
					
					<div class="col-12 col-md-6">
						<Dropdown label={_.GetLabel("Account Type")} placeholder="Choose" items={[
							{text: "Checking", value: 1},
							{text: "Saving", value: 2}
							]} />
					</div>
					<div class="col-12 col-md-6">
						<Input label="Additional Information" bind:value={kycData.bankNotes}/>
					</div>
				</div>

				<span class="t-6 mb-0 fs90">Option 2:</span>
				<p class="fs110 t-6 mb-4">Connect bank account using Plaid (US only)</p>
				<Button text="Connect Using Plaid" kind="default round" icon="add-plus" iconSize="xxs" />

				<h6 class="mb-4 mt-5">Electronic Signature</h6>
				<div class="row g-3">
					<div class="col-12">
						<Input required label={_.GetLabel("Full Name")} size="lg" bind:value={kycData.electronicSignature1} />
					</div>
					<div class="col-12">
						<Checkbox className="t-6 mb-4 mt-3" required bind:checked={kycData.electronicSignature2} text="I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date." />
					</div>
				</div>
				
				<Button text="Submit For Approval" kind="primary round" validate="_kyc" size="lg" className="AlignCenter" on:submit={()=>submitUserKYC()} />

			</div>
		{/if}
	
		{#if activeStep == "identity"}
			SUM SUB
		{/if}

	</div>
</div>


{#if modalOpen}
<svelte:component
    bind:open={modalOpen}
    this={modalComponent}
    data={modalData}
    {...modalProps}
/>
{/if}



<style>
	.registerPage_i {max-width: 800px;}
</style>

