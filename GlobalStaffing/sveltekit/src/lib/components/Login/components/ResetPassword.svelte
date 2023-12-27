<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Input } from '$lib/services/elements';
	import type { Login } from '../services';
	import { onMount } from 'svelte';

	export let core: Login;

	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_resetPass d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
		<div class="w100 p30 text-center">
			<h5 class="db text-center mb-2">{_.GetLabel('Recover Your Password')}</h5>
			<p class="fs90 mb-0">{_.GetHelp('recoverPass')}</p>
		</div>
		<hr class="w100 m0 p0" />
		<div class="w100 p30">
			<Input required label="Email Address" type="email" size="xl" placeholder="Your Email Address" className="mb-4" bind:value={core.resetPassEmail} on:enterKey={() => core.requestPassResetCode()} />
			<Button text="Recover" size="lg" className="w100" validate="_resetPass" onClick={() => core.requestPassResetCode()} />
		</div>
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._resetPass {
		max-width: 500px;
	}
</style>
