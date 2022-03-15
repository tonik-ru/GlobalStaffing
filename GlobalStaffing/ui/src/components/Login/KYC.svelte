<script lang="ts">
    import _ from '../../services/utilities/languages';
    import {
        Button,
        Input,
        Dropdown,
        Checkbox,
        StepsBar,
        SvgIcon,
        ModalHandler,
        CustomValidator,
        Link,
    } from './../../services/elements';
    import { getCountries, getStates } from '../../services/misc/getCountriesStates';
    import { createEventDispatcher, onMount } from 'svelte';
    import Dropzone from 'svelte-file-dropzone';
    import { KYC, KYCInterface, KYCMethods } from './services';
    import { accountInformation } from '../../services/utilities/stores';
    import WalletLoader from '../loaders/WalletLoader.svelte';

    export let data = undefined;

    KYCInterface.update((value) => {
        value.objects = { ...KYCMethods.objects };
        value.objects['kycData'] = data && data.data ? { ...data.data } : undefined;
        value.objects['kycLookup'] = data && data.lookup ? data.lookup : undefined;
        value.objects['kycDataNew'] = data && data.data ? { ...data.data } : undefined;
        return value;
    });

    const core = new KYC();
    const dispatch = createEventDispatcher();

    let countries;
    let states;
    // let ssnLbl = "Social Security Number";

    onMount(async () => {
        countries = await getCountries();
        await core.wizardStep(1);
    });

    const requestStates = async (country) => {
        states = await getStates(country);
    };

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
        dispatch('complete');
    }

    let manualBank = false;

    console.log($KYCInterface);
</script>

<!-- ##################### -->
<svelte:head>
    <script async src="https://static.sumsub.com/idensic/static/sns-websdk-builder.js"></script>
</svelte:head>

<div class="registerPage_i z2 w100 d-flex flex-column align-items-center justify-content-center">
    {#if !$KYCInterface.states.kycComplete}
        {#if $KYCInterface.objects.kycData.kycMode == 'user'}
            <h5 class="mt-3">User Verification</h5>
        {:else}
            <h5 class="mt-3">Business Verification</h5>
        {/if}
        <!-- <span class:mb-4={$KYCInterface.objects.kycData.kycMode != "user" || $KYCInterface.states.kycComplete}>kycReason</span> -->
    {/if}

    {#if activeStep != 'identity' && $KYCInterface.objects.kycData.kycMode == 'user'}
        <StepsBar
            className="mb-4 mt-5 bbStepsBarKYC"
            completed={$KYCInterface.states.kycComplete}
            steps={[
                { step: 'information', name: _.GetLabel('Information') },
                { step: 'identity', name: _.GetLabel('Identity') },
            ]}
            bind:activeStep />
    {/if}

    {#if !$KYCInterface.states.kycComplete}
        {#if $KYCInterface.objects.kycData && $KYCInterface.objects.kycDataNew && activeStep == 'information'}
            <div
                class="_kyc d-flex flex-column p-4 pb-0 align-content-center align-items-start w100 bg-white b-r">
                <div class="w100">
                    {#if $KYCInterface.states.preStep}
                        <h4>User Information & Documents</h4>
                        <p>
                            In order to sucessfully complete your KYC, you will need to provide the
                            following:
                        </p>
                        <ul class="kyc_dpc_info mb-5">
                            <li>
                                <div class="d-flex align-items-start gap-2">
                                    <SvgIcon size={24} sizeH={17} icon="user-mini" />Basic user
                                    information
                                </div>
                            </li>
                            <li>
                                <div class="d-flex align-items-start gap-2">
                                    <SvgIcon
                                        className="flex-shrink-0"
                                        size={24}
                                        sizeH={21}
                                        icon="passport" />
                                    <div class="d-flex flex-column gap-0">
                                        <span class="lh-1">Identity document</span>
                                        <span class="kyc_doc_exp db w100"
                                            >Identity document (International Passport, ID card,
                                            Driver's license, Residence permit)</span>
                                    </div>
                                </div>
                            </li>
                            <li>
                                <div class="d-flex align-items-start gap-2">
                                    <SvgIcon size={24} icon="location" />Address information
                                </div>
                            </li>
                            <li>
                                <div class="d-flex align-items-start gap-2">
                                    <SvgIcon
                                        className="flex-shrink-0"
                                        size={24}
                                        sizeH={21}
                                        icon="document" />
                                    <div class="d-flex flex-column gap-0">
                                        <span class="lh-1"> Proof of residence </span>
                                        <span class="kyc_doc_exp db w100"
                                            >Document with your address visible and not older than 3
                                            months(Utility Bill, Credit Card Statement, etc)</span>
                                    </div>
                                </div>
                            </li>
                        </ul>

                        <Button
                            text="Continue"
                            kind="primary round"
                            validate="_kyc"
                            size="lg"
                            className="AlignCenter"
                            on:submit={() => ($KYCInterface.states.preStep = false)} />
                    {:else}
                        <h6 class="mb-4">User Information</h6>
                        <div class="row g-3">
                            <div class="col-12 col-md-12">
                                <Input
                                    required
                                    label={_.GetLabel('First Name')}
                                    disabled={$KYCInterface.objects.kycData.firstName}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.firstName} />
                            </div>
                            <div class="col-12 col-md-12">
                                <Input
                                    required
                                    label={_.GetLabel('Last Name')}
                                    disabled={$KYCInterface.objects.kycData.lastName}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.lastName} />
                            </div>

                            <div class="col-12 col-md-12">
                                <Input
                                    required
                                    label={_.GetLabel('Mobile Phone')}
                                    disabled={$KYCInterface.objects.kycData.mobile}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.mobile} />
                            </div>
                            <div class="col-12 col-md-12">
                                <Input
                                    required
                                    type="email"
                                    label={_.GetLabel('Email Address')}
                                    disabled={$KYCInterface.objects.kycData.emailAddress}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.emailAddress} />
                            </div>

                            {#if $KYCInterface.objects.kycData.kycMode == 'user'}
                                <div class="col-12 col-md-12">
                                    <Input
                                        required
                                        type="date"
                                        label="Date of Birth"
                                        disabled={$KYCInterface.objects.kycData.dob &&
                                            !$KYCInterface.objects.kycData.dob.startsWith('000')}
                                        size="lg"
                                        bind:value={$KYCInterface.objects.kycDataNew.dob} />
                                </div>
                                <!-- <div class="col-12 col-md-12">
                                    <Input label="Occupation" size="lg" disabled={$KYCInterface.objects.kycData.occupation} bind:value={$KYCInterface.objects.kycDataNew.occupation} />
                                </div> -->

                                <!-- <div class="col-12 col-md-12">
                                    <Input label={ssnLbl} size="lg" required disabled={$KYCInterface.objects.kycData.ssn} bind:value={$KYCInterface.objects.kycDataNew.ssn} />
                                </div>
                                <div class="col-12 col-md-12">
                                    <Input label="Gross Income" required size="lg" bind:value={$KYCInterface.objects.kycDataNew.grossIncome} />
                                </div>
                                <div class="col-12 col-md-12">
                                    <Dropdown label="Source of Income" size="lg" placeholder="Choose" items={$KYCInterface.objects.kycLookup.incomeSource} itemsConstructor="text:Value,value:ID" />
                                </div> -->
                            {/if}
                        </div>

                        {#if $KYCInterface.objects.kycData.kycMode != 'user'}
                            <h6 class="mb-4 mt-5">Account Information</h6>
                            <div class="row g-3">
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Purpose of This Account"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.accountPurpose}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .accountPurpose} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Expected Monthly Deposits"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.monthlyDeposit}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .depositNumber} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Expected Monthly Deposit Volume"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.depositVolume}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .depositVolume} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Expected Monthly Withdrawals"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.monthlyWithdrawal}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .withdrawNumber} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Expected Monthly Withdrawal Volume"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.withdrawVolume}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .withdrawVolume} />
                                </div>
                            </div>

                            <h6 class="mb-4 mt-5">Business Information</h6>
                            <div class="row g-3">
                                <div class="col-12">
                                    <Input
                                        required
                                        label="Legal Name"
                                        size="lg"
                                        bind:value={$KYCInterface.objects.kycDataNew.legalName} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Company Type"
                                        placeholder="Choose"
                                        items={$KYCInterface.objects.kycLookup.companyType}
                                        itemsConstructor="text:Value,value:ID"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .companyType} />
                                </div>
                                <div class="col-12">
                                    <Input
                                        required
                                        label="Tax Identification Number"
                                        bind:value={$KYCInterface.objects.kycDataNew.taxID} />
                                </div>
                                <div class="col-12">
                                    <Input
                                        type="date"
                                        required
                                        size="lg"
                                        label="Date of Business Established"
                                        bind:value={$KYCInterface.objects.kycDataNew
                                            .businessDate} />
                                </div>
                                <div class="col-12">
                                    <Dropdown
                                        required
                                        label="Is Your Institution Publicly Owned?"
                                        placeholder="Choose"
                                        bind:selectedValue={$KYCInterface.objects.kycDataNew
                                            .publicBusiness}
                                        items={[
                                            { text: 'No', value: 0 },
                                            { text: 'Yes', value: 1 },
                                        ]} />
                                </div>
                                <div class="col-12">
                                    <Input
                                        label="Website"
                                        size="lg"
                                        bind:value={$KYCInterface.objects.kycDataNew.website} />
                                </div>
                            </div>

                            <h6 class="mb-1 mt-5">Beneficial Owners</h6>
                            <p class="mb-3">
                                Directly or indirectly owns more than 10% of the Applicant or has
                                effective control over the Applicant.
                            </p>
                            <div class="row g-3">
                                <div class="col-12">
                                    <Input
                                        required
                                        size="lg"
                                        label="First And Last Name With Address (separate by comma)"
                                        bind:value={$KYCInterface.objects.kycDataNew
                                            .beneficialOwners} />
                                </div>
                            </div>
                        {/if}

                        <h6 class="mb-4 mt-5">
                            {#if $KYCInterface.objects.kycData.kycMode == 'user'}Address Information{:else}Business
                                Registered Address{/if}
                        </h6>
                        <div class="row g-3">
                            <div class="col-12">
                                <Dropdown
                                    allowInitialRun
                                    id="kyc_country"
                                    addressAutocomplete={{
                                        addressInputID: 'kyc_address1',
                                        postcodeInputID: 'kyc_zip',
                                        stateSelectID: 'kyc_state',
                                        cityInputID: 'kyc_city',
                                    }}
                                    required
                                    label={_.GetLabel('Country')}
                                    items={countries}
                                    search
                                    flags
                                    placeholder="Choose Country"
                                    itemsConstructor="text:name,value:code"
                                    bind:selectedValue={$KYCInterface.objects.kycDataNew
                                        .countryCode}
                                    on:select={() =>
                                        requestStates(
                                            $KYCInterface.objects.kycDataNew.countryCode
                                        )} />
                            </div>
                            <div class="col-12">
                                <Input
                                    id="kyc_address1"
                                    required
                                    label={_.GetLabel('Address 1')}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.address1} />
                            </div>

                            <div class="col-12">
                                <Input
                                    id="kyc_address2"
                                    label={_.GetLabel('Address 2')}
                                    size="lg"
                                    bind:value={$KYCInterface.objects.kycDataNew.address2} />
                            </div>
                            <div class="col-12">
                                <Input
                                    id="kyc_city"
                                    required
                                    size="lg"
                                    label={_.GetLabel('City')}
                                    bind:value={$KYCInterface.objects.kycDataNew.city} />
                            </div>

                            <div class="col-12">
                                <Dropdown
                                    id="kyc_state"
                                    required
                                    label={_.GetLabel('State')}
                                    search
                                    items={states}
                                    bind:selectedValue={$KYCInterface.objects.kycDataNew.state}
                                    itemsConstructor="text:Value,value:ID" />
                            </div>
                            <div class="col-12">
                                <Input
                                    id="kyc_zip"
                                    required
                                    label={_.GetLabel('Zip')}
                                    bind:value={$KYCInterface.objects.kycDataNew.postalCode} />
                            </div>
                            {#if $KYCInterface.objects.kycData.kycMode != 'user'}
                                <div class="col-12">
                                    <Input
                                        label="Operating Address (if different)"
                                        size="lg"
                                        bind:value={$KYCInterface.objects.kycDataNew
                                            .operatingAddress} />
                                </div>
                            {/if}
                        </div>

                        <!-- <hr class="my-5"> -->

                        <!-- <h6 class="mb-1 mt-0">Bank Connection (Optional)</h6>
                        <p>Banking information is optional and will unlock withdraw to bank account features.</p>

                        {#if $KYCInterface.objects.kycDataNew.countryCode == "US"}
                            <Button text="Connect Bank Using Plaid" kind="default round" icon="add-plus" iconSize="xxxs" className="mt-1" />
                            
                            <Link text="No Plaid? Enter bank information manually." className="fs90 db mt-2 mb-1" onClick={()=> manualBank = true}/>

                            <h6 class="fs100 mt-4 mb-3" class:dn={!manualBank}>Bank Information</h6>
                        {/if}

                        
                        <div class="row mb-4 g-3" class:dn={!manualBank && $KYCInterface.objects.kycDataNew.countryCode == "US"}>
                            <div class="col-12">
                                <Input label={_.GetLabel("Routing #")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankRoutingNum} />
                            </div>
                            <div class="col-12">
                                <Input label={_.GetLabel("Account #")} size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankAccountNum} />
                            </div>
                            
                            <div class="col-12">
                                <Dropdown label={_.GetLabel("Account Type")} placeholder="Choose" items={$KYCInterface.objects.kycLookup.accountType} itemsConstructor="text:Value,value:ID" />
                            </div>
                            <div class="col-12">
                                <Input label="Additional Information" size="lg" bind:value={$KYCInterface.objects.kycDataNew.bankNotes}/>
                            </div>
                        </div> -->

                        {#if $KYCInterface.objects.kycData.kycMode != 'user'}
                            <hr class="my-5" />
                            <h6 class="mb-1 mt-5">Company Formation Documentation</h6>
                            <p class="mb-2">
                                We are looking for the document you were issues when your company
                                was formed in the US.
                            </p>

                            <span class="fs80 text-muted mb-3 db w100"
                                >E.g. Articles of Incorporation / Articles of Organization / Assumed
                                Name Certificate / Certificate of Good Standing / Other Business
                                Documentation / Trust Agreement / Certificate of Formation</span>

                            <!-- <input type="file" id="bankStatements" on:change={handleFile} multiple /> -->
                            <div class="row mb-1">
                                <div class="col-12 col-md-6">
                                    <CustomValidator
                                        selected={$KYCInterface.objects.businessDocuments &&
                                        $KYCInterface.objects.businessDocuments.accepted
                                            ? true
                                            : false} />
                                    <Dropzone
                                        containerClasses="b-r-i bg-lightgrey c-p p-4"
                                        accept={['image/*', '.pdf']}
                                        on:drop={(e) => core.handleFilesSelect(e, 5)}>
                                        <div class="p-2 d-flex gap-2 align-items-center ns ni">
                                            <SvgIcon
                                                icon="upload"
                                                className="text-default"
                                                size="sm" />
                                            <span class="db text-start t-6 text-default"
                                                >Drag & drop here or <span class="link">click</span>
                                                to upload (PDF/JPG/PNG)</span>
                                        </div>
                                    </Dropzone>
                                    {#if $KYCInterface.objects.businessDocuments}
                                        <ol>
                                            {#each $KYCInterface.objects.businessDocuments.accepted as item, i}
                                                {#if item.Value2}
                                                    <li
                                                        class="d-flex align-items-center justify-content-between gap-2">
                                                        <span class="text-muted"
                                                            >{item.Value2}</span>
                                                        {#if item.Value3 == 'True'}
                                                            <SvgIcon
                                                                icon="check-circle-green"
                                                                size="xxs"
                                                                data-tip="Verified" />
                                                        {:else}
                                                            <SvgIcon
                                                                icon="animated-loader"
                                                                size="xxs"
                                                                data-tip="Pending Verification" />
                                                        {/if}
                                                    </li>
                                                {:else}
                                                    <li
                                                        class="d-flex align-items-center justify-content-between gap-2">
                                                        <span>{item.name}</span>
                                                        <Button
                                                            icon="trash-o"
                                                            kind="danger"
                                                            size="xs"
                                                            onClick={(e) =>
                                                                core.handleRemoveFile(e, i, 5)} />
                                                    </li>
                                                {/if}
                                            {/each}
                                        </ol>
                                    {/if}
                                </div>
                            </div>

                            <h6 class="mb-3 mt-4">EIN Verification Letter</h6>
                            <p class="mb-3">
                                We'll accept these IRS documents: Form CP 575, a 147c letter, an
                                IRS-returned SS-4, or a screenshot of the IRS website with your EIN
                                in it.
                            </p>

                            <!-- <input type="file" id="bankStatements" on:change={handleFile} multiple /> -->
                            <div class="row mb-3">
                                <div class="col-12 col-md-6">
                                    <CustomValidator
                                        selected={$KYCInterface.objects.EINDocument &&
                                        $KYCInterface.objects.EINDocument.accepted
                                            ? true
                                            : false} />
                                    <Dropzone
                                        containerClasses="b-r-i bg-lightgrey c-p p-4"
                                        accept={['image/*', '.pdf']}
                                        on:drop={(e) => core.handleFilesSelect(e, 4)}>
                                        <div class="p-2 d-flex gap-2 align-items-center ns ni">
                                            <SvgIcon
                                                icon="upload"
                                                className="text-default"
                                                size="sm" />
                                            <span class="db text-start t-6 text-default"
                                                >Drag & drop here or <span class="link">click</span>
                                                to upload (PDF/JPG/PNG)</span>
                                        </div>
                                    </Dropzone>
                                    {#if $KYCInterface.objects.EINDocument}
                                        <ol>
                                            {#each $KYCInterface.objects.EINDocument.accepted as item, i}
                                                {#if item.Value2}
                                                    <li
                                                        class="d-flex align-items-center justify-content-between gap-2">
                                                        <span class="text-muted"
                                                            >{item.Value2}</span>
                                                        {#if item.Value3 == 'True'}
                                                            <SvgIcon
                                                                icon="check-circle-green"
                                                                size="xxs"
                                                                data-tip="Verified" />
                                                        {:else}
                                                            <SvgIcon
                                                                icon="animated-loader"
                                                                size="xxs"
                                                                data-tip="Pending Verification" />
                                                        {/if}
                                                    </li>
                                                {:else}
                                                    <li
                                                        class="d-flex align-items-center justify-content-between gap-2">
                                                        <span>{item.name}</span>
                                                        <Button
                                                            icon="trash-o"
                                                            kind="danger"
                                                            size="xs"
                                                            onClick={(e) =>
                                                                core.handleRemoveFile(e, i, 5)} />
                                                    </li>
                                                {/if}
                                            {/each}
                                        </ol>
                                    {/if}
                                </div>
                            </div>
                        {/if}

                        <div class="db w100 my-3">
                            <span class="fs80 text-center w100 db"
                                >By proceeding, I confirm that all information submitted, to the
                                best of my knowledge, is true, accurate and up-to-date.</span>
                        </div>

                        <!-- <div class="row g-3">
                            <div class="col-12">
                                <Checkbox className="t-6 mb-4 mt-1" bind:checked={$KYCInterface.objects.kycDataNew.electronicSignature2} text="I confirm that all information submitted, to the best of my knowledge, is true, accurate and up-to-date." />
                            </div>
                        </div> -->

                        <Button
                            text="Continue"
                            kind="primary round"
                            validate="_kyc"
                            size="lg"
                            className="AlignCenter"
                            on:submit={() => core.saveKYC()} />
                        <!-- <Button text="Force Upload" kind="warning round" size="lg" className="AlignCenter" onClick={()=>core.saveKYC()} /> -->
                    {/if}
                </div>
            </div>
        {/if}

        {#if activeStep == 'identity'}
            <!-- {#if !$KYCInterface.objects.sumsubLoaded}
                    <div class="mt-4 dt w100">
                        <WalletLoader />
                        <WalletLoader />
                    </div>
                {/if} -->

            <div id="sumSubPanel" class="w100 loadingBlock" />
        {/if}
    {:else}
        <div
            class="kyc_complete z2 w100 d-flex flex-column align-items-center justify-content-center">
            <div
                class="_kycdone d-flex flex-column p30 py-5 align-content-center align-items-center w100 bg-white b-r">
                <SvgIcon icon="animated-success" size="lg" className="mb-3" />
                <h5>Thank you for trusting us!</h5>
                <p class="text-center">
                    Your KYC was submitted successfully. We are waiting for your identity
                    verification.<br />Once it is verified, you will be notified by our team.
                </p>
                {#if $accountInformation && ($accountInformation.customerState == 1 || $accountInformation.customerState == 3)}
                    <Button
                        text="Continue To Dashboard"
                        kind="primary round mb-2"
                        size="lg"
                        onClick={() => window.location.replace('/wallets')} />
                    <Button
                        text="Close"
                        kind="default round"
                        size="sm"
                        className="btn-w1"
                        onClick={() => dispatch('logout')} />
                {:else}
                    <Button
                        text="Close"
                        kind="primary round"
                        size="lg"
                        onClick={() => dispatch('logout')} />
                {/if}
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
        data={$KYCInterface.objects.modal.modalData
            ? $KYCInterface.objects.modal.modalData
            : undefined}
        {...$KYCInterface.objects.modal.modalProps
            ? $KYCInterface.objects.modal.modalProps
            : undefined} />
{/if}

<style>
    .registerPage_i {
        max-width: 800px;
    }
    ol {
        margin: 10px 0;
        padding: 0;
    }
    ol li {
        margin: 0;
        padding: 0;
        font-size: 12px;
        line-height: 14px;
    }
    ol li:not(:last-child) {
        margin-bottom: 5px;
    }
    :global(.bbStepsBarKYC) {
        max-width: 600px !important;
    }

    :global(#sumSubPanel) {
        height: 450px !important;
        overflow: hidden !important;
        transition: all 0.3s ease;
    }
    :global(#sumSubPanel.initialized) {
        height: auto !important;
        overflow: visible !important;
    }
    :global(#sumSubPanel iframe) {
        margin-bottom: -20px !important;
        min-height: 200px;
    }

    .kyc_dpc_info {
        list-style: none;
        margin: 0;
        padding: 0;
    }
    .kyc_dpc_info li {
        margin: 0;
        padding: 7px 0;
    }
    .kyc_dpc_info li span.kyc_doc_exp {
        font-size: 12px;
    }
</style>
