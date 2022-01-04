<script lang="ts">
    import { createEventDispatcher, onMount } from 'svelte';
    import Dropzone from "svelte-file-dropzone";

    import {KYC, KYCInterface, KYCMethods} from '../../../../src/components/Login/services';
    import ModalHandler from '../../../../src/components/modals/ModalHandler.svelte';
		import {Button, Input, Dropdown, Checkbox, Steps, SvgIcon} from '../../../../src/services/elements';
    import {getCountries, getStates} from '../../../../src/services/misc/getCountriesStates';
		import fetch from '../../../../src/services/utilities/fetch';
    import _ from '../../../../src/services/utilities/languages';
	
		export let data = undefined;
	
	KYCInterface.update(value => {
        value.objects = {...KYCMethods.objects}
        value.objects["kycData"] = data && data.data ? {...data.data} : undefined;
        value.objects["kycLookup"] = data && data.lookup ? data.lookup : undefined;
        value.objects["kycDataNew"] = data && data.data ? {...data.data} : undefined;
        return value;
    });

	const core = new KYC;
	const dispatch = createEventDispatcher();

	let countries;
	let states;
	let ssnLbl = "Social Security Number";
	
	onMount(async()=> {
		countries = await getCountries();
	});
	
	core.wizardStep(1);
	
	const requestStates = async (country) => {
		states = await getStates(country);
	}
	
	//let documents = [];
	// const uploadFiles = async (acceptedFiles) => {
	// 	//let data = await new FormData()
	// 	//data.append('file', target.target.files[0]);
	// 	//data.append('type', target.target.id);
	// 	//documents.push(target)
	// 	//console.log(documents);
	// 	console.log(acceptedFiles)
	// 	let data = await new FormData();
	// 	acceptedFiles.forEach(file => {
	// 		data.append("file", file);
	// 	})
	// 	console.log(data)
	// 	debugger
	// 	//const upload = await fetch.POSTFILE("SaveKYCdoc",acceptedFiles);
	// 	//console.log(upload);
	// 	// acceptedFiles.forEach((file) => {
			
			
	// 	// });

	// }

	
	$: activeStep = $KYCInterface.states.activeStep;
	$: if ($KYCInterface.states.kycComplete) {
		dispatch("complete");
	}

	let files = {
		accepted: [],
		rejected: []
	};

	const handleFilesSelect = async (e) => {
		const { acceptedFiles, fileRejections } = e.detail;
		files.accepted = [...files.accepted, ...acceptedFiles];
		files.rejected = [...files.rejected, ...fileRejections];
		//uploadFiles(acceptedFiles)

		let data = await new FormData();
		let getFiles = e.detail.event.target.files;
		
		for (let i = 0; i < getFiles.length; i++) {
			data.append('file', getFiles[i]);
			data.append('type', "bank statements");
		}

		const upload = await fetch.POSTFILE("SaveKYCdoc",data);
		console.log(upload);
		
	}

	const handleRemoveFile = (e, index) => {
		files.accepted.splice(index, 1);
		files.accepted = [...files.accepted];
	}

	console.log($KYCInterface)

</script>

<!-- ##################### -->
<svelte:head>
	<script async src="https://static.sumsub.com/idensic/static/sns-websdk-builder.js"></script>
</svelte:head>


	<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">

		{#if !$KYCInterface.states.kycComplete}
			<h2>Account Verification</h2>
			<!-- <span class:mb-4={$KYCInterface.objects.kycData.kycMode != "user" || $KYCInterface.states.kycComplete}>kycReason</span> -->
		{/if}

		{#if activeStep != "identity" && $KYCInterface.objects.kycData.kycMode == "user"}
			<Steps
				className="mb-4 mt-5"
				completed={$KYCInterface.states.kycComplete}
				steps={[
					{step: 'information', name: _.GetLabel("Information")}, 
					{step: 'identity', name: _.GetLabel("Identity")},
				]}
				bind:activeStep
			/>
		{/if}

		{#if !$KYCInterface.states.kycComplete}
			{#if $KYCInterface.objects.kycData && $KYCInterface.objects.kycDataNew && activeStep == "information"}
			<div class="_kyc d-flex flex-column p30 align-content-center align-items-start w100 bg-white b-r shadow-normal">
				<div class="w100">

					<h6 class="mb-4">User Information</h6>
					<div class="row g-3">
						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("First Name")} disabled={$KYCInterface.objects.kycData.firstName} size="lg" bind:value={$KYCInterface.objects.kycDataNew.firstName} />
						</div>
						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("Last Name")} disabled={$KYCInterface.objects.kycData.lastName} size="lg" bind:value={$KYCInterface.objects.kycDataNew.lastName} />
						</div>

						<div class="col-12 col-md-6">
							<Input required label={_.GetLabel("Mobile Phone")} disabled={$KYCInterface.objects.kycData.mobile} size="lg" bind:value={$KYCInterface.objects.kycDataNew.mobile} />
						</div>
						<div class="col-12 col-md-6">
							<Input required type="email" label={_.GetLabel("Email Address")} disabled={$KYCInterface.objects.kycData.emailAddress} size="lg" bind:value={$KYCInterface.objects.kycDataNew.emailAddress} />
						</div>

						{#if $KYCInterface.objects.kycData.kycMode == "user"}
							<div class="col-12 col-md-6">
								<Input required type="date" label="Date of Birth" disabled={$KYCInterface.objects.kycData.dob && !$KYCInterface.objects.kycData.dob.startsWith("000")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.dob} />
							</div>
							<div class="col-12 col-md-6">
								<Input label="Occupation" size="lg" disabled={$KYCInterface.objects.kycData.occupation} bind:value={$KYCInterface.objects.kycDataNew.occupation} />
							</div>

							<div class="col-12 col-md-4">
								<Input label={ssnLbl} size="lg" required disabled={$KYCInterface.objects.kycData.ssn} bind:value={$KYCInterface.objects.kycDataNew.ssn} />
							</div>
							<div class="col-12 col-md-4">
								<Input label="Gross Income" size="lg" bind:value={$KYCInterface.objects.kycDataNew.grossIncome} />
							</div>
							<div class="col-12 col-md-4">
								<Dropdown label="Source of Income" size="lg" placeholder="Choose" items={$KYCInterface.objects.kycLookup.incomeSource} itemsConstructor="text:Value,value:ID" />
							</div>
						{/if}
					</div>

					{#if $KYCInterface.objects.kycData.kycMode != "user"}
						<h6 class="mb-4 mt-5">Account Information</h6>
						<div class="row g-3">
							<div class="col-12 col-md-6">
								<Dropdown required label="Purpose of This Account" placeholder="Choose" items={$KYCInterface.objects.kycLookup.accountPurpose} itemsConstructor="text:Value,value:ID" bind:selectedValue={$KYCInterface.objects.kycDataNew.accountPurpose} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Deposits" placeholder="Choose" items={$KYCInterface.objects.kycLookup.monthlyDeposit} itemsConstructor="text:Value,value:ID" bind:selectedValue={$KYCInterface.objects.kycDataNew.depositNumber} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Deposit Volume" placeholder="Choose" items={$KYCInterface.objects.kycLookup.depositVolume} itemsConstructor="text:Value,value:ID"bind:selectedValue={$KYCInterface.objects.kycDataNew.depositVolume} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Withdrawals" placeholder="Choose" items={$KYCInterface.objects.kycLookup.monthlyWithdrawal} itemsConstructor="text:Value,value:ID" bind:selectedValue={$KYCInterface.objects.kycDataNew.withdrawNumber} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Expected Monthly Withdrawal Volume" placeholder="Choose" items={$KYCInterface.objects.kycLookup.withdrawVolume} itemsConstructor="text:Value,value:ID" bind:selectedValue={$KYCInterface.objects.kycDataNew.withdrawVolume} />
							</div>
						</div>

						<h6 class="mb-4 mt-5">Business Information</h6>
						<div class="row g-3">
							<div class="col-12 col-md-6">
								<Input required label="Legal Name" size="lg" bind:value={$KYCInterface.objects.kycDataNew.legalName} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Company Type" placeholder="Choose" items={$KYCInterface.objects.kycLookup.companyType} itemsConstructor="text:Value,value:ID" bind:selectedValue={$KYCInterface.objects.kycDataNew.companyType} />
							</div>
							<div class="col-12 col-md-6">
								<Input required label="Tax Identification Number" bind:value={$KYCInterface.objects.kycDataNew.taxID} />
							</div>
							<div class="col-12 col-md-6">
								<Input type="date" required size="lg" label="Date of Business Established" bind:value={$KYCInterface.objects.kycDataNew.businessDate} />
							</div>
							<div class="col-12 col-md-6">
								<Dropdown required label="Is Your Institution Publicly Owned?" placeholder="Choose" bind:selectedValue={$KYCInterface.objects.kycDataNew.publicBusiness} items={[
									{text: "No", value: 0},
									{text: "Yes", value: 1}
									]}/>
							</div>
							<div class="col-12 col-md-6">
								<Input label="Website" size="lg" bind:value={$KYCInterface.objects.kycDataNew.website} />
							</div>
						</div>

						<h6 class="mb-1 mt-5">Beneficial Owners</h6>
						<p class="mb-3">Directly or indirectly owns more than 10% of the Applicant or has effective control over the Applicant.</p>
						<div class="row g-3">
							<div class="col-12">
								<Input required size="lg" label="First And Last Name With Address (separate by comma)" bind:value={$KYCInterface.objects.kycDataNew.beneficialOwners} />
							</div>
						</div>
					{/if}

					
					<h6 class="mb-4 mt-5">{#if $KYCInterface.objects.kycData.kycMode == "user"}Address Information{:else}Business Registered Address{/if}</h6>
					<div class="row g-3">
						<div class="col-12">
							<Dropdown required label={_.GetLabel("Country")} items={countries} search flags placeholder="Choose Country" itemsConstructor="text:name,value:code" bind:selectedValue={$KYCInterface.objects.kycDataNew.countryCode} on:select={()=>requestStates($KYCInterface.objects.kycDataNew.countryCode)} />
						</div>
						<div class="col-12">
							<Input required label={_.GetLabel("Address 1")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.address1} />
						</div>

						<div class="col-12">
							<Input label={_.GetLabel("Address 2")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.address2}/>
						</div>
						<div class="col-12">
							<Input required size="lg" label={_.GetLabel("City")} bind:value={$KYCInterface.objects.kycDataNew.city} />
						</div>

						<div class="col-12">
							<Dropdown required label={_.GetLabel("State")} search items={states} bind:selectedValue={$KYCInterface.objects.kycDataNew.state} itemsConstructor="text:Value,value:ID" />
						</div>
						<div class="col-12">
							<Input required label={_.GetLabel("Zip")} bind:value={$KYCInterface.objects.kycDataNew.postalCode} />
						</div>
						{#if $KYCInterface.objects.kycData.kycMode != "user"}
							<div class="col-12">
								<Input label="Operating Address (if different)" size="lg" bind:value={$KYCInterface.objects.kycDataNew.operatingAddress} />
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
							<Input label={_.GetLabel("Routing #")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankRoutingNum} />
						</div>
						<div class="col-12 col-md-6">
							<Input label={_.GetLabel("Account #")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankAccountNum} />
						</div>
						
						<div class="col-12 col-md-6">
							<Dropdown label={_.GetLabel("Account Type")} placeholder="Choose" items={$KYCInterface.objects.kycLookup.accountType} itemsConstructor="text:Value,value:ID" />
						</div>
						<div class="col-12 col-md-6">
							<Input label="Additional Information" size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankNotes}/>
						</div>
					</div>

					{#if $KYCInterface.objects.kycDataNew.countryCode == "US"}
						<span class="t-6 mb-0 fs90 text-muted">Option 2:</span>
						<p class="fs110 t-6 mb-4">Connect bank account using Plaid (US only)</p>
						<Button text="Connect Using Plaid" kind="default round" icon="add-plus" iconSize="xxxs" />
					{/if}

					<hr class="my-5">

					{#if $KYCInterface.objects.kycData.kycMode != "user"}
						<h6 class="mb-1 mt-5">Business Verification</h6>
						<p class="mb-4">All documents are required. Please provide the reason for not submitting any of the documents.</p>
						
						<!-- <input type="file" id="bankStatements" on:change={handleFile} multiple /> -->
						<div class="row">
							<div class="col-12 col-md-6">
								<h6 class="mb-3 fs100">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4" accept={['image/*', '.pdf']} on:drop={handleFilesSelect}>
									<div class="p-2 d-flex gap-2 align-items-center">
										<SvgIcon icon="upload" className="text-default" size="sm" />
										<span class="db text-start t-6 text-default">Drag & drop here or <a href='javascript:void(0)'>click</a> to upload (PDF/JPG/PNG)</span>
									</div>
								</Dropzone>
								<ol>
								{#each files.accepted as item, i}
									<li class="d-flex align-items-center justify-content-between gap-2"><span>{item.name}</span>
										<Button icon="trash-o" kind="danger" size="xs" onClick={e => handleRemoveFile(e, i)} />
									</li>
								{/each}
								</ol>
							</div>
							<!-- <div class="col-12 col-md-6">
								<h6 class="mb-3 fs100">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4" on:drop={handleFilesSelect}>
									<div class="p-2 d-flex gap-2 align-items-center">
										<SvgIcon icon="upload" className="text-default" size="sm" />
										<span class="db text-start t-6 text-default">Drag & drop here or <a href='javascript:void(0)'>click</a> to upload (PDF/JPG/PNG)</span>
									</div>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
							<div class="col-12 col-md-6">
								<h6 class="mb-3 fs100">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4" on:drop={handleFilesSelect}>
									<div class="p-2 d-flex gap-2 align-items-center">
										<SvgIcon icon="upload" className="text-default" size="sm" />
										<span class="db text-start t-6 text-default">Drag & drop here or <a href='javascript:void(0)'>click</a> to upload (PDF/JPG/PNG)</span>
									</div>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div>
							<div class="col-12 col-md-6">
								<h6 class="mb-3 fs100">Bank Statements</h6>
								<Dropzone containerClasses="b-r-i bg-lightgrey c-p p-4" on:drop={handleFilesSelect}>
									<div class="p-2 d-flex gap-2 align-items-center">
										<SvgIcon icon="upload" className="text-default" size="sm" />
										<span class="db text-start t-6 text-default">Drag & drop here or <a href='javascript:void(0)'>click</a> to upload (PDF/JPG/PNG)</span>
									</div>
								</Dropzone>
								<ol>
								{#each files.accepted as item}
									<li>{item.name}</li>
								{/each}
								</ol>
							</div> -->
						</div>

						<Input label="Note" size="lg" />

						<hr class="my-5">
					{/if}

					<h6 class="mb-4 mt-0">Electronic Signature</h6>
					<div class="row g-3">
						<div class="col-12">
							<Input required label={_.GetLabel("Full Name")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.electronicSignature1} />
						</div>
						<div class="col-12">
							<Checkbox className="t-6 mb-4 mt-3" required bind:checked={$KYCInterface.objects.kycDataNew.electronicSignature2} text="I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date." />
						</div>
					</div>
					
					<Button text="Continue" kind="primary round" validate="_kyc" size="lg" className="AlignCenter" on:submit={()=>core.saveKYC()} />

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


<!-- {#if $KYCInterface.objects.modal && $KYCInterface.objects.modal.modalOpen}
<svelte:component
    bind:open={$KYCInterface.objects.modal.modalOpen}
    this={$KYCInterface.objects.modal.modalComponent ? $KYCInterface.objects.modal.modalComponent : undefined}
    data={$KYCInterface.objects.modal.modalData ? $KYCInterface.objects.modal.modalData : undefined}
    {...$KYCInterface.objects.modal.modalProps ? $KYCInterface.objects.modal.modalProps : undefined}
/>
{/if} -->

{#if $KYCInterface.objects.modal && $KYCInterface.objects.modal.modalOpen}
	<ModalHandler
		bind:open={$KYCInterface.objects.modal.modalOpen}
		type={$KYCInterface.objects.modal.modalType}
		data={$KYCInterface.objects.modal.modalData ? $KYCInterface.objects.modal.modalData : undefined}
		{...$KYCInterface.objects.modal.modalProps ? $KYCInterface.objects.modal.modalProps : undefined}
	/>
{/if}

<style>
	.registerPage_i {max-width: 800px;}
	ol {margin:10px 0; padding:0;}
	ol li {margin:0; padding:0; font-size:12px; line-height:14px;}
	ol li:not(:last-child) {margin-bottom: 5px;}
</style>



