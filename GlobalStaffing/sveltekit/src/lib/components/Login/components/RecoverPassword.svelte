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
	<div class="_resetPass d-flex flex-column ac-c ai-c w100 bg-white b-r shadow-normal">
		<div class="w100 p30 text-center">
			<h5 class="db text-center mb-0">Set a New Password</h5>
		</div>
		<hr class="w100 m0 p0" />
		<div class="w100 p30">
			<Input required label="New Password" type="password" size="xl" className="mb-4" bind:value={core.pass} />
			<Input required label="Confirm Password" type="password" size="xl" className="mb-4" on:enterKey={() => core.submitNewPassword()} />
			<Button text="Set New Password" size="lg" className="w100" validate="_resetPass" onClick={() => core.submitNewPassword()} />
		</div>
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._resetPass {
		max-width: 500px;
	}
</style>
