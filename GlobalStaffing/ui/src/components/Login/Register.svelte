<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Link, Input, Dropdown, Checkbox, StepsBar, Phone, ModalHandler } from './../../services/elements';
	import { createEventDispatcher, onMount } from 'svelte';
	import { RegisterInterface, Register } from './services';
	import { Regex } from '../../services/utilities/regex';

	let regKey = "EtkjEzD3nTOL8q";
	export let state:any = {}

	/*
	Public Enum eRegisterStep As Integer
		None = 0
		Start = 1
		VerifyCaptcha = 2
		VerifyRegistrationInfo = 3
		Register = 4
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

	const core = new Register();
	const dispatch = createEventDispatcher();

	let modalOpen = false;
	let modalProps = {};
	let modalComponent;
	let isMounted = false;
	onMount(async ()=> {
		// core.inviteKey = query && query.indexOf('invite=') > -1 ? query.split('invite=')[1] : '';
		// core.registerKey = query && query.indexOf('register=') > -1 ? query.split('register=')[1] : '';
		core.inviteKey = state && state.params && state.params.invite ? state.params.invite : '';
		core.registerKey = regKey
		await core.registerWizardStep(1); //OPEN TERMS FIRST STEP
		isMounted = true;

	});


	$: activeStep = $RegisterInterface.states.activeStep;
	$: trackDispatch = $RegisterInterface.objects.modal ? $RegisterInterface.objects.modal.dispatch : undefined;

	const login = () => {
		dispatch('success');
	};

	const readTerms = (type) => {
		import('../modals/Empty.svelte').then((res) => {
			modalComponent = res.default;
			modalProps['title'] = type == 1 ? _.GetLabel('Terms of Use') : _.GetLabel('Privacy Policy');
			modalProps['text'] =
				type == 1 && $RegisterInterface.objects.registerObj.terms
					? $RegisterInterface.objects.registerObj.terms
					: $RegisterInterface.objects.registerObj.privacy
					? $RegisterInterface.objects.registerObj.privacy
					: '';
			modalProps['width'] = 1000;
			modalOpen = true;
			let newObj = { ...$RegisterInterface };
			newObj.objects.modal = {
				modalComponent: modalComponent,
				modalProps: {
					title: modalProps['title'],
					text: modalProps['text'],
					width: modalProps['width'],
				},
				modalOpen: true,
			};

			RegisterInterface.update((value) => (value = newObj));
		});
	};
</script>

<!-- ##################### -->

{#if isMounted}
{#if $RegisterInterface.states.terms}
		<div class="_terms d-flex flex-column align-content-center align-items-center w100 bg-white b-r">
			<h5 class="db text-center mb-4">{_.GetLabel('Terms of Use')}</h5>
			<div class="w100 mb-4">
				<Checkbox required className="mb-4" align="start">
					<span class="db t-6 fs110">{_.GetLabel('Terms of Use')}</span>
					{_.GetHelp('termsInfo')}
					<Link text="Read {_.GetLabel('Terms of Use')}" onClick={() => readTerms(1)} />
				</Checkbox>

				<Checkbox required className="mb-4" align="start">
					<span class="db t-6 fs110">{_.GetLabel('Privacy Policy')}</span>
					{_.GetHelp('privacyInfo')}
					<Link text="Read {_.GetLabel('Privacy Policy')}" onClick={() => readTerms(2)} />
				</Checkbox>
			</div>
			<Button text="Continue" size="lg" className="round btn-w4 AlignCenter" validate="_terms" onClick={() => core.registerWizardStep(2)} />
		</div>
	{/if}

	{#if !$RegisterInterface.states.terms}
		<h5 class="db text-center mb-5">
			{#if $RegisterInterface.states.activeStep == 'user'}
				{_.GetLabel('New User Information')}
			{:else if $RegisterInterface.states.activeStep == 'security'}
				Security Questions
			{:else if $RegisterInterface.states.activeStep == 'verification' && !$RegisterInterface.states.regCompleted}
				{_.GetLabel('Enter Your Verification Codes')}
			{:else if $RegisterInterface.states.regCompleted}
				Registration Successful
			{/if}
		</h5>

		{#if !$RegisterInterface.states.regCompleted}
			<StepsBar
				className="mb-5 mt-4"
				steps={[
					{ step: 'user', name: _.GetLabel('User') },
					{ step: 'security', name: _.GetLabel('Security') },
					{ step: 'verification', name: _.GetLabel('Verification') },
				]}
				completed={$RegisterInterface.states.regCompleted}
				bind:activeStep />
		{/if}

		<div id="registerFields" class="_register d-flex flex-column align-content-center align-items-center w100">
			<div id="reg_1" class="w100 flex-column  {$RegisterInterface.states.activeStep == 'user' ? 'd-flex' : 'd-none'}">
				{#if $RegisterInterface.states.registerForm}
					<Input className="w100 mb-3" size="lg" type="email" label={_.GetLabel('Email Address')} required bind:value={core.email} />
					<Input className="w100 mb-3" size="lg" label={_.GetLabel('First Name')} required bind:value={core.fName} />
					<Input className="w100 mb-3" size="lg" label={_.GetLabel('Last Name')} required bind:value={core.lName} />
					<Phone className="w100 mb-3" size="lg" label={_.GetLabel('Mobile Phone')} required bind:phoneNumber={core.phoneN} bind:phoneCode={core.phoneC} bind:phoneCountry={core.countryCode} />
					<Input className="w100 mb-3" size="lg" label={_.GetLabel('Username')} rejectPattern={Regex.Email()} required bind:value={core.userName} />
					<Input className="w100 mb-3" size="lg" type="password" label={_.GetLabel('Password')} required bind:value={core.pass} />
					<Input className="w100 mb-3" size="lg" type="password-confirm" label={_.GetLabel('pConfirmPass')} required bind:value={core.passConfirm} />
				{/if}

				<Button text="Continue" size="lg" className="round btn-w4 AlignCenter mt-3" validate="reg_1" onClick={() => core.registerWizardStep(3)} />
			</div>

			<div id="reg_2" class="w100 flex-column  {$RegisterInterface.states.activeStep == 'security' ? 'd-flex' : 'd-none'}">
				<p class="fs100 mb-4">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>
				{#if $RegisterInterface.states.registerForm && $RegisterInterface.objects.registerObj && $RegisterInterface.objects.registerObj.questions != undefined}
					<Dropdown
						required
						label="Security Question 1"
						placeholder="Security Question 1"
						className="mb-2"
						items={$RegisterInterface.objects.registerObj.questions[1]}
						itemsConstructor="text:Value,value:ID"
						bind:selectedValue={core.q1} />
					<Input required label="Security Answer 1" size="xl" placeholder="Answer 1" className="mb-4 w100" bind:value={core.a1} />

					<Dropdown
						required
						label="Security Question 2"
						placeholder="Security Question 2"
						className="mb-2"
						items={$RegisterInterface.objects.registerObj.questions[2]}
						itemsConstructor="text:Value,value:ID"
						bind:selectedValue={core.q2} />
					<Input required label="Security Answer 2" size="xl" placeholder="Answer 2" className="mb-4 w100" bind:value={core.a2} />

					<Dropdown
						required
						label="Security Question 3"
						placeholder="Security Question 3"
						className="mb-2"
						items={$RegisterInterface.objects.registerObj.questions[3]}
						itemsConstructor="text:Value,value:ID"
						bind:selectedValue={core.q3} />
					<Input required label="Security Answer 3" size="xl" placeholder="Answer 3" className="mb-4 w100" bind:value={core.a3} />
				{/if}

				<div class="d-flex gap-2 AlignCenter">
					<Button text="Back" kind="default" icon="arrow-left" size="lg" className="round btn-w2" validate="_terms" onClick={() => core.stepBack(1)} />
					<Button text="Continue" size="lg" className="round btn-w4 AlignCenter" validate="reg_2" onClick={() => core.registerWizardStep(4)} />
				</div>
			</div>

			{#if !$RegisterInterface.states.regCompleted}
				<div id="reg_3" class="w100 flex-column  {$RegisterInterface.states.activeStep == 'verification' ? 'd-flex' : 'd-none'}">
					<p class="fs100 mb-4 text-center w80 AlignCenter">{_.GetHelp('emailCodeInfo')}</p>

					<div class="d-flex gap-2 flex-column AlignCenter mb-4">
						<Input required placeholder="Email Code" size="xl" componentClass="text-center" className="align-self-center" style="max-width:200px" bind:value={core.emailCode} />
						<Input required placeholder="SMS Code" size="xl" componentClass="text-center" className="align-self-center" style="max-width:200px" bind:value={core.smsCode} />
					</div>

					<div class="d-flex gap-2 AlignCenter">
						<Button text="Back" kind="default" icon="arrow-left" size="lg" className="round btn-w2" validate="_terms" onClick={() => core.registerWizardStep(2)} />
						<Button text={_.GetLabel('Confirm')} size="lg" className="round btn-w4 AlignCenter" validate="reg_3" onClick={() => core.registerWizardStep(5)} />
					</div>
				</div>
			{/if}

			<div id="reg_4" class="w100 flex-column  {$RegisterInterface.states.regCompleted ? 'd-flex' : 'd-none'}">
				<p class="fs100 mb-4 text-center">Your account has been created successfully. You can now login.</p>
				<Button text={_.GetLabel('login')} size="lg" className="round btn-w4 AlignCenter" onClick={() => login()} />
			</div>
		</div>
	{/if}
{/if}
<!-- {#if $RegisterInterface.objects.modal && $RegisterInterface.objects.modal.modalOpen}
<svelte:component
    bind:open={$RegisterInterface.objects.modal.modalOpen}
    this={$RegisterInterface.objects.modal.modalComponent}
    data={$RegisterInterface.objects.error ? $RegisterInterface.objects.error : undefined}
	on:close={()=> trackDispatch ? dispatch(trackDispatch) : undefined}
    {...$RegisterInterface.objects.modal.modalProps ? $RegisterInterface.objects.modal.modalProps : undefined}
/>
{/if} -->

{#if $RegisterInterface.objects.modal && $RegisterInterface.objects.modal.modalOpen}
	<ModalHandler
		bind:open={$RegisterInterface.objects.modal.modalOpen}
		type={$RegisterInterface.objects.modal.modalType}
		data={$RegisterInterface.objects.error ? $RegisterInterface.objects.error : undefined}
		on:close={() => (trackDispatch ? dispatch(trackDispatch) : undefined)}
		{...$RegisterInterface.objects.modal.modalProps ? $RegisterInterface.objects.modal.modalProps : undefined} />
{/if}

<style>
	._terms {
		max-width: 600px;
	}
	._register {
		max-width: 650px;
	}
</style>
