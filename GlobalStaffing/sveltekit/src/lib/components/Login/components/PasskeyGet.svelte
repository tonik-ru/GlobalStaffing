<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Checkbox, Input, SvgIcon } from '$lib/services/elements';
	import { loginStateSwitch } from '../services';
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
			<h5 class="db p0 mb-0 text-center">Passkey Verification</h5>
		</div>

		<hr class="!w-full m0 p0" />
		<div class="!w-full p30 flex flex-col items-center justify-center">
			<div class="relative">
				<span class="biometricIcon z2 absolute">
					<SvgIcon icon="biometric" size={40} className="text-white" />
				</span>
				<span class="passkeyCircle" />
			</div>

			<span class="fs100 t-6 w80 mw100 mt-4 mb-3 text-center">Complete verification using your Passkey</span>

			<span class=" w80 mw100 fs90 text-muted mb-2 text-center">Your browser will prompt you to complete verification using your Passkey. Please follow the instructions to complete verification.</span
			>

			<Link text="My Passkeys Are Not Available" icon="arrow-right" iconAlign="right" iconSize={10} className="fs90 t-6 mt-2" onClick={() => core.passkeysNotAvailable()} />
			<Button text="Continue" size="xl" className="!w-full mt-3" onClick={() => core.sendPasskey()} />
		</div>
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
