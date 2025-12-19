<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Input } from '$lib/services/elements';

	import { onMount } from 'svelte';

	export let core: any;

	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_resetPass ac-c w-full! bg-blur b-r ss flex flex-col items-center">
		<div class="w-full! p30 text-center">
			<h5 class="db mb-0 text-center">Set a New Password</h5>
		</div>
		<hr class="w-full! m0 p0" />
		<div class="w-full! p30">
			<Input required label="New Password" maxLength="20" type="password" size="lg" className="mb-1" bind:value={core.pass} />
			<span class="fs75 t-5 lh-1 mb-2 block"> Password must not be longer than 20 characters </span>
			<Input required label="Confirm Password" maxLength="20" type="password" size="lg" className="mb-4" on:enterKey={() => core.submitNewPassword()} />
			<Button text="Set New Password" size="lg" className="w-full!" validate="_resetPass" onClick={() => core.submitNewPassword()} />
		</div>
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="default" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._resetPass {
		max-width: 400px;
	}
</style>
