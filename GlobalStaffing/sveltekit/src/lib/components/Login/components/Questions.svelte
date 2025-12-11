<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Link, Dropdown, Input } from '$lib/services/elements';
	import { LoginInterface } from '../services';
	import type { Login } from '../services';
	import { onMount } from 'svelte';
	import SpinLoader from '$lib/components/loaders/SpinLoader.svelte';

	export let core: Login;

	let isMounted = false;

	onMount(async () => {
		isMounted = true;
	});
</script>

{#if isMounted}
	<div class="_secQ ac-c !w-full b-r shadow-normal flex flex-col items-center bg-white">
		<div class="!w-full p30 text-center">
			<h5 class="db mb-2 text-center">Set Security Questions</h5>
			<p class="fs90 mb-0">Providing security questions and answers is required. You will need to enter them for high-risk system operations, like exporting wallet keys.</p>
		</div>
		<hr class="!w-full m0 p0" />
		{#if $LoginInterface.objects.loginObj['data']}
			<div class="!w-full p30">
				<Dropdown
					required
					label="Security Question 1"
					placeholder="Security Question 1"
					className="mb-2"
					items={$LoginInterface.objects.loginObj['data'][1]}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={core.q1}
				/>
				<Input required label="Security Answer 1" placeholder="Answer 1" className="mb-4" bind:value={core.a1} />

				<Dropdown
					required
					label="Security Question 2"
					placeholder="Security Question 2"
					className="mb-2"
					items={$LoginInterface.objects.loginObj['data'][2]}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={core.q2}
				/>
				<Input required label="Security Answer 2" placeholder="Answer 2" className="mb-4" bind:value={core.a2} />

				<Dropdown
					required
					label="Security Question 3"
					placeholder="Security Question 3"
					className="mb-2"
					items={$LoginInterface.objects.loginObj['data'][3]}
					itemsConstructor="text:Value,value:ID"
					bind:selectedValue={core.q3}
				/>
				<Input required label="Security Answer 3" placeholder="Answer 3" className="mb-4" bind:value={core.a3} />

				<Button text="Continue" size="lg" className="!w-full" validate="_secQ" onClick={() => core.submitSecQ()} />
			</div>
		{:else}
			<SpinLoader delay={false} className="AlignCenter my-3" />
		{/if}
	</div>
	<Link text="Cancel" className="loginNote AlignCenter mt-1" kind="white" onClick={() => core.cancelLogin()} />
{/if}

<style>
	._secQ {
		max-width: 500px;
	}
</style>
