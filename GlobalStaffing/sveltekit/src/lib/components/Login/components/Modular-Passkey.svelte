<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Checkbox, Input, SvgIcon } from '$lib/services/elements';
	import { Login } from '../services';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';

	export let type: 'create' | 'get';
	const core = new Login();

	const dispatch = createEventDispatcher();

	const handleNoPasskeys = () => {
		dispatch('noPasskeys');
	};
</script>

<div class="d-flex flex-column ac-c ai-c w100">
	<!-- <div class="d-flex ai-c jc-c gap-2 p30">
			<h5 class="db p0 text-center mb-0">Passkey Protection</h5>
			<span class="badge badge-bba-primary fs70">NEW</span>
		</div> -->
	<div class="w100 d-flex ai-c jc-c flex-column">
		<div class="p-r">
			<span class="biometricIcon p-a z2">
				<SvgIcon icon="biometric" size={40} className="text-white" />
			</span>
			<span class="passkeyCircle" />
		</div>

		{#if type === 'create'}
			<span class="fs100 t-6 w90 mw100 text-center mt-4 mb-3">Biometric security enables you to access your account without using 2FA, ensuring that only you can access your account.</span>

			<div class="w90 mw100 mt-2 mb-1">
				<ul class="d-flex flex-column gap-1 jc-s">
					<li class="d-flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="biometric" size={20} />
						</div>
						<div class="d-flex flex-column">
							<span class="t-6">No need to use 2FA</span>
							<span class="fs75">With passkeys, you can use things like your fingerprint or face to log in and authenticate transactions.</span>
						</div>
					</li>
					<li class="d-flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="phone" size={16} />
						</div>
						<div class="d-flex flex-column">
							<span class="t-6">Works on all your device</span>
							<span class="fs75">Passkeys will automatically be available across your synched devices.</span>
						</div>
					</li>
					<li class="d-flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="shield" size={16} />
						</div>
						<div class="d-flex flex-column">
							<span class="t-6">Keep your account safe</span>
							<span class="fs75">Passkeys offer state-of-the-art phishing resistance.</span>
						</div>
					</li>
				</ul>
			</div>

			<span class="fs80 text-muted mb-2">You can modify your passkey authenticators in settings.</span>
		{:else if type === 'get'}
			<span class="fs100 t-6 w90 mw100 text-center mt-4 mb-3">Complete verification using your Passkey</span>

			<span class=" w90 mw100 fs90 text-muted mb-2 text-center">Your browser will prompt you to complete verification using your Passkey. Please follow the instructions to complete verification.</span
			>

			<Link text="My Passkeys Are Not Available" icon="arrow-right" iconAlign="right" iconSize={10} className="fs80 t-6" onClick={handleNoPasskeys} />
		{/if}

		<!-- <Button text="Add Authenticator" size="xl" className="w100 mt-3" onClick={() => core.createPasskey()} /> -->

		<!-- <span class="bbLink fs75 t-6 text-muted dib text-center AlignCenter mt-3" on:click={() => core.sendPasskey()}>Login Using Passkey</span> -->
	</div>
</div>

<style>
	.biometricIcon {
		top: 20px;
		left: 20px;
	}

	.passkeyCircle {
		display: block;
		position: relative;
		width: 80px;
		height: 80px;
		background: linear-gradient(10deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82);
		border-radius: 50%;
		z-index: 1;
		animation: animatedgradient 3.5s ease alternate infinite;
		-webkit-animation: animatedgradient 3.5s ease alternate infinite;
		background-size: 300% 300%;
	}
</style>
