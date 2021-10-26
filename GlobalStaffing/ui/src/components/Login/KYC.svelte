<script lang="ts">
	import _ from '../../services/utilities/languages';
	import {StoreSettings} from './../../services/utilities/general'
	import fetch from '../../services/utilities/fetch'
	import {FormatString} from '../../services/utilities/format';
	import {Button,Context, DataGrid, Label, Link, Device, Input, Dropdown, Search, Steps} from './../../services/elements'
	import { isMobile } from '../../services/tools';
	import {collectFingerprint} from './../../services/utilities/fingerprint';
	import { createEventDispatcher } from 'svelte';
	import {getCookie,deleteCookie,setCookie} from '../../services/utilities/cookie'

	/*
	Public Enum eLoginStatus As Integer
		None = 0
		Success = 200
		needLAD = 1
		need2fa = 20
		passReset = 30
		missingQuestions = 35
		chooseCustomer = 38
		needKYC = 42
	End Enum
	*/
	//there is /usersLogin and /usersLogoff
	
	/*
	
	Public Class LoginInput
		Public Property userid As String
		Public Property pass As String
		Public Property captcha As String
		Public Property inviteData As String
		Public Property fingerprint As String
		Public Property lad As String
		Public Property lauc As String
		Public Property lld As String
	End Class

	*/

	const dispatch = createEventDispatcher();

	let modalOpen = false;
	let modalProps;
	let modalComponent;
	let modalData = [];

	let kycObj;
	let passObj = {};

	let activeStep = "";

	const userLogin = async (object?) => {
		
		const response = await fetch.POSTJSON("usersLogin", passObj);
		if (response.ok) {
			kycObj = await response.json();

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

	wizardStep(1); //OPEN TERMS FIRST STEP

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

</script>

<!-- ##################### -->

<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">

	<h2>Account Verification</h2>
	<span>kycReason</span>

	<Steps
		className="mb-4"
		steps={[
			{step: 'information', name: _.GetLabel("Information")}, 
			{step: 'identity', name: _.GetLabel("Identity")},
		]}
		bind:activeStep
	/>

	<div class="_register d-flex flex-column p30 align-content-center align-items-start w100 bg-white b-r shadow-normal">
		{#if activeStep == "information"}
			<h6 class="mb-4">User Information</h6>
			<div class="w100">
				<div class="row g-3">
					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("First Name")} />
					</div>
					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("Last Name")} />
					</div>

					<div class="col-12 col-md-6">
						<Input required label={_.GetLabel("Mobile Phone")} />
					</div>
					<div class="col-12 col-md-6">
						<Input required type="email" label={_.GetLabel("Email Address")} />
					</div>

					<div class="col-12 col-md-6">
						<Input required type="date" label="Date of Birth" />
					</div>
					<div class="col-12 col-md-6">
						<Input label="Occupation" />
					</div>

					<div class="col-12 col-md-4">
						<Input label="Social Security Number" />
					</div>
					<div class="col-12 col-md-4">
						<Input label="Gross Income" />
					</div>
					<div class="col-12 col-md-4">
						<Dropdown label="Source of Income" size="sm" />
					</div>
				</div>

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

