<script lang="ts">
	import _ from '../../services/utilities/languages';
	import fetch from '../../services/utilities/fetch'
	import {Button, Input, Dropdown, Checkbox, Steps, SvgIcon} from './../../services/elements'
	import {getCountries, getStates} from '../../services/misc/getCountriesStates'
	import { createEventDispatcher, onMount } from 'svelte';
	import Dropzone from "svelte-file-dropzone";
	import {LOCATION_ORIGIN} from '../../services/utilities/urls'

	const dispatch = createEventDispatcher();

	export let data = undefined;

	let modalOpen = false;
	let modalProps;
	let modalComponent;
	let modalData = [];

	let kycObj;
	let passObj = {};
	let kycData = data && data.data ? data.data : undefined;
	let kycLookup = data && data.lookup ? data.lookup : undefined;
	let kycDataNew = {...kycData}

	let countries;
	let states;

	let ssnLbl = "Social Security Number";

	let kycComplete = false;

	onMount(async()=> {
		countries = await getCountries();
	})

	const requestStates = async (country) => {
		states = await getStates(country);
	}

	//KYC fields
	//end KYC fields

	let activeStep = "";

	const saveKYC = async (object?) => {
		
		if (kycDataNew) {
			passObj = kycDataNew;
		}

		const response = await fetch.POSTJSON("saveKYC", passObj);
		if (response.ok) {
			kycObj = await response.json();
			if (kycObj.data) {
				kycDataNew = kycObj.data;
			}

			console.log(kycObj);

			if (kycData && kycData.sumSubToken && kycData.kycMode == "user") {
				wizardStep(2);
			}
			
			// if Business - skip sumsub (for now) and show thank you
			if (kycData && kycData.kycMode != "user") {
				kycComplete = true;
			}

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
		} else if (step == 2) {
			activeStep = "identity";
			setTimeout(()=> {
				launchWebSdk(kycData.sumSubFlow);
			},200)
		}
	}

	wizardStep(1);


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

	const launchWebSdk = (name) => {
		let accessToken = kycData.sumSubToken;
		if (accessToken != "" && accessToken != "ERROR") {
			let applicantEmail = "";
			let applicantPhone = "";

			let snsWebSdkInstance = window["snsWebSdk"].Builder(kycData.sumSubURL, name)
				.withAccessToken(accessToken, () => {
					// EXPIRATION HANDLER
					/* generate a new token and launch WebSDK again */
				})
				.withConf({
					lang: "en",
					uiConf: {
						customCss: LOCATION_ORIGIN + "/Content/sumsub.css"
					},
					onMessage: (type, payload) => {
						console.log('WebSDK onMessage', type, payload)
						
						////if (typeof type != "undefined" && type.toString() == "idCheck.onResize") {
						////    let iframe = document.querySelector('#sum' + name + " iframe");
						////    let el_section = iframe.contentWindow.querySelector("section.content");
						////    console.log(el_section)
						////}
							
						let status = "";
						if (typeof type != "undefined" && type == "idCheck.applicantStatus") {
							status = payload.reviewStatus;
						}
						if (status == "pending") {
							/* show thank you */
							kycComplete = true;
						}
					},
					onError: (error) => {
						console.log('WebSDK onError', error)
					},
				}).build()
			snsWebSdkInstance.launch('#sumSubPanel');
		}
	}

	$: if (kycComplete) {
		dispatch("complete");
	}

	 let files = {
		accepted: [],
		rejected: []
	};

	const handleFilesSelect = (e) => {
		const { acceptedFiles, fileRejections } = e.detail;
		files.accepted = [...files.accepted, ...acceptedFiles];
		files.rejected = [...files.rejected, ...fileRejections];
	}

</script>

<!-- ##################### -->
<svelte:head>
	<script async src="https://static.sumsub.com/idensic/static/sns-websdk-builder.js"></script>
</svelte:head>


	<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">

		{#if !kycComplete}
			<h2>Account Verification</h2>
			<span class:mb-4={kycData.kycMode != "user" || kycComplete}>kycReason</span>
		{/if}

		{#if activeStep != "identity" && kycData.kycMode == "user"}
			<Steps
				className="mb-4 mt-5"
				completed={kycComplete}
				steps={[
					{step: 'information', name: _.GetLabel("Information")}, 
					{step: 'identity', name: _.GetLabel("Identity")},
				]}
				bind:activeStep
			/>
		{/if}

		{#if !kycComplete}
			{#if kycData && kycDataNew && activeStep == "information"}
			<div class="_kyc d-flex flex-column p30 align-content-center align-items-start w100 bg-white b-r shadow-normal">
				<div class="w100">

					<h6 class="mb-4">User Information</h6>
					<div class="row g-3">
						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("First Name")} disabled={kycData.firstName} size="lg" bind:value={kycDataNew.firstName} />
						</div>
						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("Last Name")} disabled={kycData.lastName} size="lg" bind:value={kycDataNew.lastName} />
						</div>

						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("Mobile Phone")} disabled={kycData.mobile} size="lg" bind:value={kycDataNew.mobile} />
						</div>
						<div class="col-12 col-md-6">
							<Input required type="email" label={_.GetLabel("Email Address")} disabled={kycData.emailAddress} size="lg" bind:value={kycDataNew.emailAddress} />
						</div>

						{#if kycData.kycMode == "user"}
							<div class="col-12 col-md-6">
								<Input required type="date" label="Date of Birth" disabled={kycData.dob} size="lg" bind:value={kycDataNew.dob} />
							</div>
							<div class="col-12 col-md-6">
								<Input label="Occupation" size="lg" disabled={kycData.occupation} bind:value={kycDataNew.occupation} />
							</div>

							<div class="col-12 col-md-4">
								<Input label={ssnLbl} size="lg" required disabled={kycData.ssn} bind:value={kycDataNew.ssn} />
							</div>
							<div class="col-12 col-md-4">
								<Input label="Gross Income" size="lg" bind:value={kycDataNew.grossIncome} />
							</div>
							<div class="col-12 col-md-4">
								<Dropdown label="Source of Income" size="lg" placeholder="Choose" items={kycLookup.incomeSource} itemsConstructor="text:Value,value:ID" />
							</div>
						{/if}
					</div>

					{#if kycData.kycMode != "user"}
						<h6 class="mb-4 mt-5">Account Information</h6>
						<div class="row g-3">
							<div class="col-12 col-md-6">
								<Dropdown required label="Purpose of This Account" placeholder="Choose" items={kycLookup.accountPurpose} itemsConstructor="text:Value,value:ID" bind:selectedValue={kycDataNew.accountPurpose} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Deposits" placeholder="Choose" items={kycLookup.monthlyDeposit} itemsConstructor="text:Value,value:ID" bind:selectedValue={kycDataNew.depositNumber} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Deposit Volume" placeholder="Choose" items={kycLookup.depositVolume} itemsConstructor="text:Value,value:ID"bind:selectedValue={kycDataNew.depositVolume} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Withdrawals" placeholder="Choose" items={kycLookup.monthlyWithdrawal} itemsConstructor="text:Value,value:ID" bind:selectedValue={kycDataNew.withdrawNumber} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Withdrawal Volume" placeholder="Choose" items={kycLookup.withdrawVolume} itemsConstructor="text:Value,value:ID" bind:selectedValue={kycDataNew.withdrawVolume} />
							</div>
						</div>

						<h6 class="mb-4 mt-5">Business Information</h6>
						<div class="row g-3">
							<div class="col-12 col-md-6">
								<Input required label="Legal Name" size="lg" bind:value={kycDataNew.legalName} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Company Type" placeholder="Choose" items={kycLookup.companyType} itemsConstructor="text:Value,value:ID" bind:selectedValue={kycDataNew.companyType} />
							</div>
							<div class="col-12 col-md-6">
								<Input required label="Tax Identification Number" bind:value={kycDataNew.taxID} />
							</div>
							<div class="col-12 col-md-6">
								<Input type="date" required size="lg" label="Date of Business Established" bind:value={kycDataNew.businessDate} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Is Your Institution Publicly Owned?" placeholder="Choose" bind:selectedValue={kycDataNew.publicBusiness} items={[
									{text: "No", value: 0},
									{text: "Yes", value: 1}
									]}/>
							</div>
							<div class="col-12 col-md-6">
								<Input label="Website" size="lg" bind:value={kycDataNew.website} />
							</div>
						</div>

						<h6 class="mb-1 mt-5">Beneficial Owners</h6>
						<p class="mb-3">Directly or indirectly owns more than 10% of the Applicant or has effective control over the Applicant.</p>
						<div class="row g-3">
							<div class="col-12">
								<Input required size="lg" label="First And Last Name With Address (separate by comma)" bind:value={kycDataNew.beneficialOwners} />
							</div>
						</div>
					{/if}

					
					<h6 class="mb-4 mt-5">{#if kycData.kycMode == "user"}Address Information{:else}Business Registered Address{/if}</h6>
					<div class="row g-3">
						<div class="col-12">
							<Dropdown required label={_.GetLabel("Country")} items={countries} search flags placeholder="Choose Country" itemsConstructor="text:name,value:code" bind:selectedValue={kycDataNew.countryCode} on:select={()=>requestStates(kycDataNew.countryCode)} />
						</div>
						<div class="col-12">
							<Input required label={_.GetLabel("Address 1")} size="lg" bind:value={kycDataNew.address1} />
						</div>

						<div class="col-12">
							<Input label={_.GetLabel("Address 2")} size="lg" bind:value={kycDataNew.address2}/>
						</div>
						<div class="col-12">
							<Input required size="lg" label={_.GetLabel("City")} bind:value={kycDataNew.city} />
						</div>

						<div class="col-12">
							<Dropdown required label={_.GetLabel("State")} search items={states} bind:selectedValue={kycDataNew.state} itemsConstructor="text:Value,value:ID" />
						</div>
						<div class="col-12">
							<Input required label={_.GetLabel("Zip")} bind:value={kycDataNew.postalCode} />
						</div>
						{#if kycData.kycMode != "user"}
							<div class="col-12">
								<Input label="Operating Address (if different)" size="lg" bind:value={kycDataNew.operatingAddress} />
							</div>
						{/if}
					</div>

					<hr class="my-5">

					<h6 class="mb-1 mt-0">Bank Connection (Optional)</h6>
					<p>Banking information is optional and will unlock withdraw to bank account features.</p>

					<span class="t-6 mb-0 fs90 text-muted">Option 1:</span>
					<p class="fs110 t-6 mb-4">Enter banking information manually</p>
					<div class="row mb-4 g-3">
						<div class="col-12 col-md-6">
							<Input label={_.GetLabel("Routing #")} size="lg" bind:value={kycDataNew.bankRoutingNum} />
						</div>
						<div class="col-12 col-md-6">
							<Input label={_.GetLabel("Account #")} size="lg" bind:value={kycDataNew.bankAccountNum} />
						</div>
						
						<div class="col-12 col-md-6">
							<Dropdown label={_.GetLabel("Account Type")} placeholder="Choose" items={kycLookup.accountType} itemsConstructor="text:Value,value:ID" />
						</div>
						<div class="col-12 col-md-6">
							<Input label="Additional Information" size="lg" bind:value={kycDataNew.bankNotes}/>
						</div>
					</div>

					{#if kycDataNew.countryCode == "US"}
						<span class="t-6 mb-0 fs90 text-muted">Option 2:</span>
						<p class="fs110 t-6 mb-4">Connect bank account using Plaid (US only)</p>
						<Button text="Connect Using Plaid" kind="default round" icon="add-plus" iconSize="xxxs" />
					{/if}

					<hr class="my-5">

					{#if kycData.kycMode != "user"}
						<h6 class="mb-1 mt-5">Business Verification</h6>
						<p class="mb-4">All documents are required. Please provide the reason for not submitting any of the documents.</p>
						
						<!-- <input type="file" id="bankStatements" on:change={handleFile} multiple /> -->
						<div class="row">
							<div class="col-12 col-md-6">
								<h6 class="mb-2">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-white shadow-ticket b-0 c-p h-primary" on:drop={handleFilesSelect}>
									<span class="db text-center">Drag & drop them here</span>
									<span class="db text-center fs85 mb-2 mt-1">OR</span>
									<Button kind="primary round btn-w1" text="Choose files to upload"></Button>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
							<div class="col-12 col-md-6">
								<h6 class="mb-2">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-white shadow-ticket b-0 c-p h-primary" on:drop={handleFilesSelect}>
									<span class="db text-center">Drag & drop them here</span>
									<span class="db text-center fs85 mb-2 mt-1">OR</span>
									<Button kind="primary round btn-w1" text="Choose files to upload"></Button>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
							<div class="col-12 col-md-6">
								<h6 class="mb-2">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-white shadow-ticket b-0 c-p h-primary" on:drop={handleFilesSelect}>
									<span class="db text-center">Drag & drop them here</span>
									<span class="db text-center fs85 mb-2 mt-1">OR</span>
									<Button kind="primary round btn-w1" text="Choose files to upload"></Button>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
							<div class="col-12 col-md-6">
								<h6 class="mb-2">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-white shadow-ticket b-0 c-p h-primary" on:drop={handleFilesSelect}>
									<span class="db text-center">Drag & drop them here</span>
									<span class="db text-center fs85 mb-2 mt-1">OR</span>
									<Button kind="primary round btn-w1" text="Choose files to upload"></Button>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
						</div>

						<Input label="Note" size="lg" />

						<hr class="my-5">
					{/if}

					<h6 class="mb-4 mt-0">Electronic Signature</h6>
					<div class="row g-3">
						<div class="col-12">
							<Input required label={_.GetLabel("Full Name")} size="lg" bind:value={kycDataNew.electronicSignature1} />
						</div>
						<div class="col-12">
							<Checkbox className="t-6 mb-4 mt-3" required bind:checked={kycDataNew.electronicSignature2} text="I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date." />
						</div>
					</div>
					
					<Button text="Continue" kind="primary round" validate="_kyc" size="lg" className="AlignCenter" on:submit={()=>saveKYC()} />

					</div>
					
				</div>
			{/if}

			{#if activeStep == "identity"}
				<div id="sumSubPanel" class="w100"></div>
			{/if}
		
		{:else}
			<div class="kyc_complete z2 w100 d-flex flex-column align-items-center justify-content-center">
				<div class="_kycdone d-flex flex-column p30 py-5 align-content-center align-items-center w100 bg-white b-r shadow-normal">
					<SvgIcon icon="animated-success" size="lg" className="mb-3" />
					<h5>Thank you for trusting us!</h5>
					<p class="text-center">Your KYC was submitted successfully. We are waiting for your identity verification.<br>Once it is verified, you will be notified by our team.</p>
					<Button text="Close" kind="primary round" size="lg" onClick={()=>dispatch("logout")} />
				</div>
			</div>
		{/if}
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

