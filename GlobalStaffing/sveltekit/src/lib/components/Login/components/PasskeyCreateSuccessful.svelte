<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Checkbox, Input, SvgIcon } from '$lib/services/elements';
	import type { Login } from '../services';
	import { Regex } from '$lib/services/utilities/regex';
	import { onMount } from 'svelte';

	export let core: Login;

	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_2fa ac-c !w-full bg-blur b-r ss flex flex-col items-center">
		<div class="p30 flex items-center justify-center gap-2">
			<h5 class="db p0 mb-0 text-center">Passkey Created</h5>
		</div>

		<hr class="!w-full m0 p0" />
		<div class="!w-full p30 flex flex-col items-center justify-center">
			<div class="relative">
				<span class="biometricIcon z2 absolute">
					<SvgIcon icon="biometric" size={40} className="text-white" />
				</span>
				<span class="passkeyCircle" />
			</div>

			<span class="fs100 t-6 w80 mw100 mt-4 mb-3 text-center">Biometric authentication successfully set up. You can now proceed to log into your account.</span>

			<!-- <span class="fs80 text-muted mb-2">You can modify your passkey authenticators in settings.</span> -->

			<Button text="Continue" size="xl" className="!w-full mt-3" onClick={() => core.gotoDashboard()} />

			<!-- <span class="bbLink fs75 t-6 text-muted dib text-center AlignCenter mt-3" on:click={() => core.sendPasskey()}>Login Using Passkey</span> -->
		</div>
	</div>
	<!-- <Link text="Skip & Keep Using 2FA" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.gotoDashboard()} /> -->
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
		background: linear-gradient(10deg, #077322, #6fba82, #6fba82, #6fba82, #19db49, #0cbfda, #04f6d5, #6fba82);
		border-radius: 50%;
		z-index: 1;
		animation: animatedgradient 3.5s ease alternate infinite;
		-webkit-animation: animatedgradient 3.5s ease alternate infinite;
		background-size: 300% 300%;
	}
</style>
