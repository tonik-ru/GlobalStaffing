<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Input, Dropdown, Checkbox, StepsBar, Phone, ModalHandler, SvgIcon } from '$lib/services/elements';
	import { createEventDispatcher, onMount } from 'svelte';
	import { RegisterInterface, Register } from './services';
	import { Regex } from '$lib/services/utilities/regex';
	import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
	import RegisterLoader from '$components/loaders/components/RegisterLoader.svelte';
	import { isDevelopment } from '$lib/services/utilities/general';

	let regKey = 'EtkjEzD3nTOL8q';
	const core = new Register();
	const dispatch = createEventDispatcher();

	let modalOpen = false;
	let modalProps: any = {};
	let modalComponent;
	let isMounted = false;
	onMount(async () => {
		await core.registerWizardStep(1);
		isMounted = true;
	});

	$: activeStep = $RegisterInterface.states.activeStep;
	$: isSubmitting = $RegisterInterface.states.isSubmitting;
	$: trackDispatch = $RegisterInterface.objects.modal ? $RegisterInterface.objects.modal.dispatch : undefined;
	$: loaderState = $RegisterInterface.states.terms ? 'terms' : activeStep || 'terms';

	const login = () => {
		dispatch('success');
	};

	const readTerms = (type: number) => {
		import('../modals/Empty.svelte').then((res) => {
			modalComponent = res.default;
			modalProps['title'] = type == 1 ? _.GetLabel('Terms of Use') : _.GetLabel('Privacy Policy');
			modalProps['text'] =
				type == 1 && $RegisterInterface.objects.registerObj.terms
					? $RegisterInterface.objects.registerObj.terms
					: $RegisterInterface.objects.registerObj.privacy
						? $RegisterInterface.objects.registerObj.privacy
						: '';
			modalProps['width'] = 800;
			modalProps['kind'] = 'message';
			modalOpen = true;
			let newObj = { ...$RegisterInterface };
			newObj.objects.modal = {
				modalComponent: modalComponent,
				modalProps: {
					title: modalProps['title'],
					text: modalProps['text'],
					width: modalProps['width'],
					kind: modalProps['kind']
				},
				modalOpen: true
			};

			RegisterInterface.update((value) => (value = newObj));
		});
	};

	$: stepNumber = activeStep === 'user' ? 1 : activeStep === 'security' ? 2 : activeStep === 'verification' ? 3 : 1;

	const devSteps = ['terms', 'user', 'security', 'verification', 'completed'];
	const devQuestions = [{ ID: 1, Value: 'Dev Question?' }];

	const devSetStep = (idx: number) => {
		RegisterInterface.update((v) => {
			v.states.terms = devSteps[idx] === 'terms';
			v.states.regCompleted = devSteps[idx] === 'completed';
			v.states.registerForm = !v.states.terms && !v.states.regCompleted;
			if (!v.states.terms && !v.states.regCompleted) v.states.activeStep = devSteps[idx];
			if (devSteps[idx] === 'security' && !v.objects.registerObj?.questions) v.objects.registerObj = { ...v.objects.registerObj, questions: { 1: devQuestions, 2: devQuestions, 3: devQuestions } };
			return v;
		});
	};

	const devStepPrev = () => {
		let current = $RegisterInterface.states.regCompleted ? 'completed' : $RegisterInterface.states.terms ? 'terms' : activeStep;
		let idx = devSteps.indexOf(current);
		idx = idx > 0 ? idx - 1 : devSteps.length - 1;
		devSetStep(idx);
	};

	const devStepNext = () => {
		let current = $RegisterInterface.states.regCompleted ? 'completed' : $RegisterInterface.states.terms ? 'terms' : activeStep;
		let idx = devSteps.indexOf(current);
		idx = (idx + 1) % devSteps.length;
		devSetStep(idx);
	};
</script>

{#if !isMounted}
	<RegisterLoader state={loaderState} />
{:else}
	{#if isDevelopment}
		<div class="fixed top-2 right-2 z-50 flex gap-1 rounded bg-black/80 p-1 text-xs">
			<button class="rounded bg-white/20 px-2 py-1 text-white hover:bg-white/30" on:click={devStepPrev}>←</button>
			<span class="px-2 py-1 text-white">{$RegisterInterface.states.regCompleted ? 'done' : $RegisterInterface.states.terms ? 'terms' : activeStep}</span>
			<button class="rounded bg-white/20 px-2 py-1 text-white hover:bg-white/30" on:click={devStepNext}>→</button>
		</div>
	{/if}

	<div class="mx-auto flex w-full max-w-lg min-w-auto flex-col px-4 py-6 lg:min-w-[500px]">
		{#if $RegisterInterface.states.terms}
			<div class="_terms flex w-full flex-col">
				<div class="mb-8 flex flex-col items-center gap-3">
					<div class="relative mb-2 flex h-16 w-16 items-center justify-center overflow-hidden rounded-2xl">
						<CanvasBlobBackground blur={1.2} speed={0.3} opacity={1} width={150} height={150} className="absolute inset-0" />
						<SvgIcon icon="terms" size={28} className="relative z-10 text-white" />
					</div>
					<h4 class="m0 text-center text-2xl font-bold tracking-tight">{_.GetLabel('Terms of Use')}</h4>
					<p class="t-5 m0 text-center text-sm">Please review and accept our terms before continuing</p>
				</div>

				<div class="mx-auto mb-8 flex max-w-[380px] flex-col gap-4">
					<div class="bg-frame flex items-start gap-3 rounded-2xl p-4">
						<Checkbox required className="mt-1" />
						<div class="flex flex-1 flex-col gap-1">
							<span class="font-semibold">{_.GetLabel('Terms of Use')}</span>
							<span class="t-5 text-sm">{_.GetHelp('termsInfo')}</span>
							<Link text="Read full terms" kind="primary" className="mt-1 text-sm" onClick={() => readTerms(1)} />
						</div>
					</div>

					<div class="bg-frame flex items-start gap-3 rounded-2xl p-4">
						<Checkbox required className="mt-1" />
						<div class="flex flex-1 flex-col gap-1">
							<span class="font-semibold">{_.GetLabel('Privacy Policy')}</span>
							<span class="t-5 text-sm">{_.GetHelp('privacyInfo')}</span>
							<Link text="Read privacy policy" kind="primary" className="mt-1 text-sm" onClick={() => readTerms(2)} />
						</div>
					</div>
				</div>

				<Button text="Accept & Continue" size="xl" className="w-full" kind="primary" validate="_terms" onClick={() => core.registerWizardStep(2)} disabled={$RegisterInterface.states.isSubmitting} />
			</div>
		{:else}
			<div class="flex w-full flex-col">
				<div class="mb-6 flex flex-col items-center gap-3">
					{#if $RegisterInterface.states.regCompleted}
						<div class="relative mb-2 flex h-16 w-16 items-center justify-center overflow-hidden rounded-2xl">
							<CanvasBlobBackground blur={1.2} speed={0.3} opacity={1} width={150} height={150} className="absolute inset-0" color1="#22c55e" color2="#16a34a" color3="#86efac" />
							<SvgIcon icon="check-circle-green" size={28} className="relative z-10 text-white" />
						</div>
						<h4 class="m0 text-center text-2xl font-bold tracking-tight">Registration Complete</h4>
						<p class="t-5 m0 text-center text-sm">Your account has been created successfully</p>
					{:else}
						<div class="relative mb-2 flex h-16 w-16 items-center justify-center overflow-hidden rounded-2xl">
							<CanvasBlobBackground blur={1.2} speed={0.3} opacity={1} width={150} height={150} className="absolute inset-0" />
							{#if activeStep === 'user'}
								<SvgIcon icon="user-full" size={26} className="relative z-10 text-white" />
							{:else if activeStep === 'security'}
								<SvgIcon icon="shield" size={28} className="relative z-10 text-white" />
							{:else}
								<SvgIcon icon="pin-code" size={28} className="relative z-10 text-white" />
							{/if}
						</div>
						<h4 class="m0 text-center text-2xl font-bold tracking-tight">
							{#if activeStep === 'user'}
								Create Your Account
							{:else if activeStep === 'security'}
								Security Questions
							{:else}
								Verify Your Identity
							{/if}
						</h4>
						<p class="t-5 m0 text-center text-sm">
							{#if activeStep === 'user'}
								Enter your personal details to get started
							{:else if activeStep === 'security'}
								Set up recovery questions for account security
							{:else}
								Enter the verification codes we sent you
							{/if}
						</p>
					{/if}
				</div>

				{#if !$RegisterInterface.states.regCompleted}
					<div class="mb-6 flex items-center justify-center gap-2">
						{#each [1, 2, 3] as step}
							<div class="flex items-center gap-2">
								<div
									class="flex h-8 w-8 items-center justify-center rounded-full text-sm font-semibold transition-all {step < stepNumber
										? 'bg-green-500 text-white'
										: step === stepNumber
											? 'bg-primary text-white'
											: 'bg-default-dark t-5'}"
								>
									{#if step < stepNumber}
										<SvgIcon icon="check" size={14} />
									{:else}
										{step}
									{/if}
								</div>
								{#if step < 3}
									<div class="h-0.5 w-8 rounded {step < stepNumber ? 'bg-green-500' : 'bg-default-dark'}" />
								{/if}
							</div>
						{/each}
					</div>
				{/if}

				<div id="registerFields" class="flex w-full flex-col">
					<div id="reg_1" class="w-full flex-col gap-4 {activeStep === 'user' ? 'flex' : 'hidden'}">
						{#if $RegisterInterface.states.registerForm}
							<div class="grid grid-cols-2 gap-3">
								<Input className="w-full" size="lg" label={_.GetLabel('First Name')} required bind:value={core.fName} preventPattern={Regex.firstLastName()} />
								<Input className="w-full" size="lg" label={_.GetLabel('Last Name')} required bind:value={core.lName} preventPattern={Regex.firstLastName()} />
							</div>
							<Input className="w-full" size="lg" type="email" label={_.GetLabel('Email Address')} required bind:value={core.email} />
							<Phone className="w-full" size="lg" label={_.GetLabel('Mobile Phone')} required bind:phoneNumber={core.phoneN} bind:phoneCode={core.phoneC} bind:phoneCountry={core.countryCode} />
							<Input className="w-full" size="lg" label={_.GetLabel('Username')} rejectPattern={Regex.Email()} required bind:value={core.userName} />
							<div class="grid grid-cols-2 gap-3">
								<Input className="w-full" size="lg" type="password" label={_.GetLabel('Password')} required bind:value={core.pass} />
								<Input className="w-full" size="lg" type="password-confirm" label={_.GetLabel('pConfirmPass')} required bind:value={core.passConfirm} />
							</div>
						{/if}

						<Button text="Continue" size="xl" className="w-full mt-2" kind="primary" validate="reg_1" onClick={() => core.registerWizardStep(3)} disabled={$RegisterInterface.states.isSubmitting} />
					</div>

					<div id="reg_2" class="w-full flex-col gap-4 {activeStep === 'security' ? 'flex' : 'hidden'}">
						<p class="t-5 m0 text-sm">Security questions help protect your account. You'll need these answers for sensitive operations like exporting wallet keys.</p>

						{#if $RegisterInterface.states.registerForm && $RegisterInterface.objects.registerObj?.questions}
							<div class="flex flex-col gap-2">
								<Dropdown
									required
									label="Security Question 1"
									placeholder="Select a question"
									items={$RegisterInterface.objects.registerObj.questions[1]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q1}
								/>
								<Input required size="lg" placeholder="Your answer" className="w-full" bind:value={core.a1} />
							</div>
							<div class="flex flex-col gap-2">
								<Dropdown
									required
									label="Security Question 2"
									placeholder="Select a question"
									items={$RegisterInterface.objects.registerObj.questions[2]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q2}
								/>
								<Input required size="lg" placeholder="Your answer" className="w-full" bind:value={core.a2} />
							</div>
							<div class="flex flex-col gap-2">
								<Dropdown
									required
									label="Security Question 3"
									placeholder="Select a question"
									items={$RegisterInterface.objects.registerObj.questions[3]}
									itemsConstructor="text:Value,value:ID"
									bind:selectedValue={core.q3}
								/>
								<Input required size="lg" placeholder="Your answer" className="w-full" bind:value={core.a3} />
							</div>
						{/if}

						<div class="mt-2 flex gap-3">
							<Button text="Back" kind="default wire" size="xl" className="flex-1" onClick={() => core.stepBack(1)} disabled={$RegisterInterface.states.isSubmitting} />
							<Button text="Continue" size="xl" className="flex-[3]" kind="primary" validate="reg_2" onClick={() => core.registerWizardStep(4)} disabled={$RegisterInterface.states.isSubmitting} />
						</div>
					</div>

					{#if !$RegisterInterface.states.regCompleted}
						<div id="reg_3" class="w-full flex-col items-center gap-4 {activeStep === 'verification' ? 'flex' : 'hidden'}">
							<p class="t-5 m0 text-center text-sm">{_.GetHelp('emailCodeInfo')}</p>

							<div class="flex w-full flex-col gap-3">
								<div class="flex flex-col gap-1">
									<span class="t-5 text-xs font-medium tracking-wider uppercase">Email Code</span>
									<Input required placeholder="Enter 6-digit code" size="xl" componentClass="text-center tracking-widest font-mono text-lg" className="w-full" bind:value={core.emailCode} />
								</div>
								<div class="flex flex-col gap-1">
									<span class="t-5 text-xs font-medium tracking-wider uppercase">SMS Code</span>
									<Input required placeholder="Enter 6-digit code" size="xl" componentClass="text-center tracking-widest font-mono text-lg" className="w-full" bind:value={core.smsCode} />
								</div>
							</div>

							<div class="mt-2 flex w-full gap-3">
								<Button text="Back" kind="default wire" size="xl" className="flex-1" onClick={() => core.stepBack(2)} />
								<Button text={_.GetLabel('Confirm')} size="xl" className="flex-[3]" kind="primary" validate="reg_3" onClick={() => core.registerWizardStep(5)} disabled={$RegisterInterface.states.isSubmitting} />
							</div>
						</div>
					{/if}

					<div id="reg_4" class="w-full flex-col gap-4 {$RegisterInterface.states.regCompleted ? 'flex' : 'hidden'}">
						<Button text="Start Using Your Account" size="xl" className="w-full mt-8" kind="primary" onClick={() => login()} />
					</div>
				</div>
			</div>
		{/if}
	</div>
{/if}

{#if $RegisterInterface.objects.modal && $RegisterInterface.objects.modal.modalOpen}
	<ModalHandler
		bind:open={$RegisterInterface.objects.modal.modalOpen}
		type={$RegisterInterface.objects.modal.modalKind}
		data={$RegisterInterface.objects.error ? $RegisterInterface.objects.error : undefined}
		on:close={() => (trackDispatch ? dispatch(trackDispatch) : undefined)}
		{...$RegisterInterface.objects.modal.modalProps ? $RegisterInterface.objects.modal.modalProps : undefined}
	/>
{/if}
