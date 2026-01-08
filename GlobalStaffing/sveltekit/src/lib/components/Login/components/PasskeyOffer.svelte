<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Checkbox, Input, SvgIcon } from '$lib/services/elements';
	import type { Login } from '../services';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';

	export let core: Login;

	let isMounted = false;
	let dontAskAgain = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_2fa ac-c bg-blur b-r ss flex w-full! flex-col items-center">
		<div class="p30 flex items-center justify-center gap-2">
			<h5 class="db p0 mb-0 text-center">Passkey Protection</h5>
			<span class="badge badge-bba-primary fs70">NEW</span>
		</div>

		<hr class="m0 p0 w-full!" />
		<div class="p30 flex w-full! flex-col items-center justify-center">
			<div class="relative">
				<span class="biometricIcon z2 absolute">
					<SvgIcon icon="biometric" size={40} className="text-white" />
				</span>
				<span class="passkeyCircle" />
			</div>

			<span class="fs100 t-6 w70 mw100 mt-4 mb-3 text-center">Biometric security enables you to access your account without using 2FA, ensuring that only you can access your account.</span>

			<div class="w70 mt-2 mb-1">
				<ul class="flex flex-col justify-start gap-1">
					<li class="flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="biometric" size={20} />
						</div>
						<div class="flex flex-col">
							<span class="t-6">No need to use 2FA</span>
							<span class="fs75">With passkeys, you can use things like your fingerprint or face to log in and authenticate transactions.</span>
						</div>
					</li>
					<li class="flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="phone" size={16} />
						</div>
						<div class="flex flex-col">
							<span class="t-6">Works on all your device</span>
							<span class="fs75">Passkeys will automatically be available across your synched devices.</span>
						</div>
					</li>
					<li class="flex flex-row gap-2">
						<div style="width:25px; min-width:25px;">
							<SvgIcon icon="shield" size={16} />
						</div>
						<div class="flex flex-col">
							<span class="t-6">Keep your account safe</span>
							<span class="fs75">Passkeys offer state-of-the-art phishing resistance.</span>
						</div>
					</li>
				</ul>
			</div>

			<span class="fs80 text-muted mb-2">You can modify your passkey authenticators in settings.</span>

			<Link text="Link Existing Passkeys" icon="biometric" iconSize={14} className="AlignCenter mt-1 t-6 fs90" onClick={() => core.checkExistingPasskeys()} />

			<!-- <span class="bbLink fs75 t-6 text-muted dib text-center AlignCenter mt-3" on:click={() => core.checkExistingPasskeys()}>Use Existing Passkeys</span> -->

			<Button text="Add New Authenticator" size="xl" className="w-full! mt-3" onClick={() => core.createPasskey()} />
		</div>
	</div>
	<Button
		text="Skip"
		kind="default"
		className="btn-w2 mt-3"
		size="xs"
		icon="arrow-right"
		iconAlign="right"
		iconSize={6}
		iconClass="ms-2!"
		onClick={() => (dontAskAgain ? core.skipPasskeyOffer() : core.gotoDashboard())}
	/>
	<div class="mt-2 flex items-center justify-center gap-2">
		<Checkbox bind:checked={dontAskAgain} text="Don't ask again for this device" size="xs" />
	</div>
{/if}

<style>
	._2fa {
		max-width: 500px;
	}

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
