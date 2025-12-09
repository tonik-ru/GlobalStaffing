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
	<div class="_2fa d-flex flex-column ac-c ai-c w100 bg-blur b-r ss">
		<div class="d-flex ai-c jc-c gap-2 p30">
			<h5 class="db p0 text-center mb-0">Passkey Verification</h5>
		</div>

		<hr class="w100 m0 p0" />
		<div class="w100 p30 d-flex ai-c jc-c flex-column">
			<div class="position-relative">
				<span class="biometricIcon position-absolute z2">
					<SvgIcon icon="biometric" size={40} className="text-white" />
				</span>
				<span class="passkeyCircle" />
			</div>

			<span class="fs100 t-6 w80 mw100 text-center mt-4 mb-3">Complete verification using your Passkey</span>

			<span class=" w80 mw100 fs90 text-muted mb-2 text-center">Your browser will prompt you to complete verification using your Passkey. Please follow the instructions to complete verification.</span
			>

			<Link text="My Passkeys Are Not Available" icon="arrow-right" iconAlign="right" iconSize={10} className="fs90 t-6 mt-2" onClick={() => core.passkeysNotAvailable()} />
			<Button text="Continue" size="xl" className="w100 mt-3" onClick={() => core.sendPasskey()} />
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
