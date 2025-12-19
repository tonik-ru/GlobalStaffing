<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { eLoginStates } from '$lib/services/misc/types';
	import { Button, Link, Input } from '$lib/services/elements';
	import { LoginInterface } from '../services';
	import type { Login } from '../services';
	import { scale } from 'svelte/transition';
	import { circOut } from 'svelte/easing';
	import { onMount } from 'svelte';

	export let core: Login;

	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div in:scale={{ duration: 400, start: 0.8, opacity: 1, easing: circOut }} class="_resetPass ac-c w-full! b-r shadow-normal flex flex-col items-center bg-white">
		{#if $LoginInterface.state !== eLoginStates.TempPassConfirm}
			<div class="w-full!">
				<div class="w-full! p30 text-center">
					<h5 class="db mb-0 text-center">Set a New Password</h5>
				</div>
				<hr class="w-full! m0 p0" />
				<div class="w-full! p30">
					<Input required label="New Password" type="password" maxLength="20" size="xl" className="mb-4" bind:value={core.tempPass} />
					<Input required label="Confirm Password" type="password-confirm" maxLength="20" size="xl" className="mb-4" on:enterKey={() => core.submitNewPassword()} />
					<Button text="Set New Password" size="lg" className="w-full!" validate="_resetPass" onClick={() => core.tempPassSubmitNew(false)} />
				</div>
			</div>
		{:else}
			<div in:scale={{ duration: 300, start: 0.8, opacity: 1, easing: circOut }} class="w-full! text-center">
				<div class="w-full! p30">
					<h5 class="db mb-0 text-center">Confirm SMS Code</h5>
				</div>
				<hr class="w-full! m0 p0" />
				<div class="w-full! p30">
					<Input required placeholder="SMS Code" type="number" size="xl" className="mb-4" bind:value={core.authentication.sms} />
					<Button text="Confirm New Password" size="lg" className="w-full!" validate="_resetPass" onClick={() => core.tempPassSubmitNew(true)} />
				</div>
			</div>
		{/if}
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._resetPass {
		max-width: 500px;
	}
</style>
