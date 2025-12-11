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
	<div class="_resetPass ac-c !w-full bg-blur b-r ss flex flex-col items-center">
		<div class="!w-full p30 text-center">
			<h5 class="db mb-2 text-center">{_.GetLabel('Recover Your Password')}</h5>
			<p class="fs90 mb-0">{_.GetHelp('recoverPass')}</p>
		</div>
		<hr class="!w-full m0 p0" />
		<div class="!w-full p30">
			<Input required label="Email Address" type="email" size="xl" placeholder="Your Email Address" className="mb-4" bind:value={core.resetPassEmail} on:enterKey={() => core.requestPassResetCode()} />
			<Button text="Recover" size="lg" className="!w-full" validate="_resetPass" onClick={() => core.requestPassResetCode()} />
		</div>
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="default" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._resetPass {
		max-width: 400px;
	}
</style>
