<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { Input, ModalHandler, SvgIcon } from '../../services/elements';

	const dispatch = createEventDispatcher();

	export let data;
	export let open = false;
	export let width = 430;

	let authentication: any = {};
	let message = 'Please enter ';
	let answers = {};

	const handleAuthReturn = () => {
		authentication = { ...authentication, ...answers };
		data = authentication;
		dispatch('submit');
	};
	if (data) {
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
</script>

{#if data && open}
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
		on:submit={handleAuthReturn}>
		<p>{message || ''}</p>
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
							componentClass=" s__2 mx-auto text-center border-round mb-2" />
					</div>
				{/each}
				<hr />
			{/if}
		{/if}

		{#if data.pin}
			<Input
				type="text"
				nativeAutocomplete={false}
				required="silent"
				placeholder="PIN Code"
				autocomplete="off"
				bind:value={authentication.pin}
				componentClass=" s__2 mx-auto text-center border-round mb-2" />
		{/if}

		{#if data.sms}
			<Input
				type="text"
				nativeAutocomplete={false}
				required="silent"
				placeholder="SMS Code"
				autocomplete="off"
				bind:value={authentication.sms}
				componentClass=" s__2 mx-auto text-center border-round mb-2" />
		{/if}

		{#if data.email}
			<Input
				type="text"
				nativeAutocomplete={false}
				required="silent"
				placeholder="Email Code"
				autocomplete="off"
				bind:value={authentication.email}
				componentClass=" s__2 mx-auto text-center border-round mb-2" />
		{/if}
		{#if data.pass}
			<Input
				type="password"
				nativeAutocomplete={false}
				required="silent"
				placeholder="Password"
				autocomplete="off"
				bind:value={authentication.pass}
				componentClass=" s__2 mx-auto text-center border-round mb-2" />
		{/if}

		{#if data.twoFA}
			<Input
				type="text"
				required="silent"
				nativeAutocomplete={false}
				placeholder="2FA Code"
				autocomplete="off"
				bind:value={authentication.twoFA}
				componentClass=" s__2 mx-auto text-center border-round mb-2" />
		{/if}
	</ModalHandler>
{/if}
