<script lang="ts">
	import { createEventDispatcher, onDestroy, onMount } from 'svelte';
	import { Input, ModalHandler, SvgIcon, Countdown } from '../../services/elements';
	import Storage from '../../services/utilities/storage';
	import { Regex } from '../../services/utilities/regex';
	const dispatch = createEventDispatcher();

	export let data: any;
	export let open = false;
	export let width = 430;
	export let note = '';
	let storage = new Storage();

	let authentication: any = {};
	let message = 'Please enter ';
	let answers: any = {};
	let userAgreement = false;
	let pauseCountDowns = false;

	const handleAuthReturn = () => {
		authentication = { ...authentication, ...answers };
		data = authentication;
		pauseCountDowns = true;
		dispatch('submit');
	};

	const handleAgreement = () => {
		userAgreement = true;
		storage.setCookie('fiatBankAgreement', '1', 1);
		authentication.agreement = true;
		handleAuthReturn();
	};

	const rejectAgreement = () => {
		userAgreement = true;
		storage.deleteCookie('fiatBankAgreement');
	};

	onMount(() => {
		pauseCountDowns = false;

		if (storage.getCookie('fiatBankAgreement') == '1') {
			userAgreement = true;
		}

		if (data) {
			if (userAgreement && !data.agreement) {
				data.agreement = true;
			}
			if (data.twoFA) {
				message += 'Two-factor authentication code, ';
			}
			if (data.email) {
				message += 'Email verification code, ';
			}
			if (data.pass) {
				message += 'Your Password, ';
			}
			if (data.sms) {
				message += 'SMS verification code, ';
			}
			if (data.question) {
				message += 'Security questions answers, ';
			}
			message = message.slice(0, -2);
		}
	});

	onDestroy(() => {
		userAgreement = false;
	});
</script>

{#if data && open}
	{#if data.agreementContent && !data.agreement}
		<ModalHandler
			bind:open
			actionText="Agree & Continue"
			closeButtonText="Reject"
			type="Modal"
			widget
			icon="/app/2fa-icon.svg"
			iconSize={45}
			title="Agreement Confirmation Required"
			width={800}
			componentClass="text-center"
			keepOpen={false}
			validate
			differentiateCloseClick
			on:clickclose={rejectAgreement}
			on:close
			on:submit={handleAgreement}
			{...$$restProps}
		>
			<div class="overflow-y-a db w100 text-start" style="max-height:40vh;">
				{data.agreementContent}
			</div>
		</ModalHandler>
	{:else}
		<ModalHandler
			bind:open
			actionText="Confirm"
			type="Modal"
			widget
			icon="/app/2fa-icon.svg"
			iconSize={45}
			title="Authentication Required"
			{width}
			componentClass="text-center"
			keepOpen={false}
			validate
			on:close
			on:clickclose
			on:submit={handleAuthReturn}
			{...$$restProps}
		>
			{#if message}
				<p>{message}</p>
			{/if}

			{#if data.question}
				{#if data.questionList}
					{#each data.questionList as question, index}
						<div class="mb-2">
							<p>{question}</p>
							<Input
								type="text"
								required="silent"
								placeholder="Answer"
								autocomplete="off"
								nativeAutocomplete={false}
								bind:value={answers['q' + (index + 1)]}
								className="w100 maxW70 mx-auto"
								componentClass=" s__2 w100 mx-auto text-center border-round mb-2"
							/>
						</div>
					{/each}
					<hr />
				{/if}
			{/if}

			{#if data.pin}
				<Input
					type="pin"
					inputmode="numeric"
					nativeAutocomplete={false}
					required="silent"
					placeholder="PIN Code"
					autocomplete="off"
					bind:value={authentication.pin}
					className="w100 maxW70 mx-auto"
					componentClass=" s__2 w100 mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.sms}
				<Input
					type="text"
					nativeAutocomplete={false}
					required="silent"
					placeholder="SMS Code"
					autocomplete="off"
					bind:value={authentication.sms}
					className="w100 maxW70 mx-auto"
					componentClass=" s__2 w100 mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.email}
				<Input
					type="text"
					nativeAutocomplete={false}
					required="silent"
					placeholder="Email Code"
					autocomplete="off"
					bind:value={authentication.email}
					className="w100 maxW70 mx-auto"
					componentClass=" s__2 w100 mx-auto text-center border-round mb-2"
				/>
			{/if}
			{#if data.pass}
				<Input
					type="password"
					nativeAutocomplete={false}
					required="silent"
					placeholder="Password"
					autocomplete="off"
					bind:value={authentication.pass}
					className="w100 maxW70 mx-auto"
					componentClass=" s__2 w100 mx-auto text-center border-round mb-2"
				/>
			{/if}

			{#if data.twoFA}
				<div class="p-r mx-auto mb-2 w100 maxW70">
					<Input
						minLength="6"
						maxLength="6"
						type="search"
						inputmode="numeric"
						preventPattern={Regex.twoFa()}
						rejectPattern={Regex.twoFa()}
						required="silent"
						nativeAutocomplete={false}
						placeholder="2FA Code"
						name="2fa"
						bind:value={authentication.twoFA}
						componentClass=" s__2 mx-auto w100 text-center border-round"
					/>
					<div class="p-a l-r" style="top:2px;">
						<Countdown
							isClock
							restartOnReachEnd
							devideFactor={2}
							pulse={4}
							pause={pauseCountDowns}
							timeBasedClass={{ timeleft: 3, class: 'danger' }}
							tiny
							reverse
							style="width:25px;"
							className="p-2 m-0 text-muted-light"
							on:done={() => (authentication.twoFA = '')}
						/>
					</div>
				</div>
			{/if}

			{#if note}
				<p class="m-3 t-6 text-center">{note}</p>
			{/if}
		</ModalHandler>
	{/if}
{/if}
