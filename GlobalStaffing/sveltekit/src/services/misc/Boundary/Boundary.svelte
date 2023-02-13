<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { get } from 'svelte/store';
	import { isProduction } from '../../utilities/general';
	import { Button, ModalHandler } from '../../elements';
	import ActivityLoader from '../../../components/loaders/ActivityLoader.svelte';
	import { latestFetchStatus } from '../../utilities/stores';

	export let error: any = null;
	export let onError = console.error;
	export let silent = false;
	export let allowRetry = false;
	export let allowHelp = true;

	const dispatch = createEventDispatcher();

	$: retryC = 0;

	$: if ($error && onError) onError($error);
	let help = false;

	/*
        NOTE FOR VITE AND HMR
        I’ve also noticed that this package has an issue with Vite and HMR –
        the error is shown on initial page load but after HMR the error component disappears completely. This won’t affect production though!
        Needs testing on Vite and if needed removed from the dev env as in reality this is only needed for production!
    */

	let retrying = false;

	let retryTimeout: NodeJS.Timeout;
	let autoRetryCount = 0;
	const handleRetry = async () => {
		console.log('retry');
		dispatch('retry');
		retrying = true;
		clearTimeout(retryTimeout);
		retryTimeout = setTimeout(() => {
			let gLatestStat = get(latestFetchStatus);
			if (gLatestStat === -1 && autoRetryCount < 10) {
				clearTimeout(retryTimeout);
				handleRetry();
				autoRetryCount += 1;
				console.log('loop retry');
				return;
			}
			autoRetryCount = 0;
			if (gLatestStat == 200) {
				retryC += 1;
				retrying = false;
				$error = null;
				error = null;
			}
			retrying = false;
		}, 1500);
	};
</script>

{#key retryC}
	{#if retrying}
		<ActivityLoader height="70" />
	{:else if $error}
		{#if !silent}
			<div class="error bg-white ss p-3 b-r d-flex w100 flex-column gap-2 text-center">
				<b>{!isProduction ? $error.message : 'Problem loading data'}</b>
				<div class="d-flex flex-row gap-1 ai-c jc-c align-self-center AlignCenter">
					{#if allowRetry}
						<Button kind="default round" className="btn-w2 AlignCenter" size="sm" text="Retry" icon="ccw" onClick={handleRetry} />
					{/if}
					{#if allowHelp}
						<Button kind="default round" className="btn-w2 AlignCenter" size="sm" text="Contact Support" icon="helpdesk" onClick={() => (help = !help)} />
					{/if}
				</div>
				{#if !isProduction}
					<pre class="trace fs80 text-break p0 m0 text-start">
                        {$error.stack}
                    </pre>
				{/if}
			</div>
		{/if}
	{:else}
		<slot />
	{/if}
{/key}

{#if help}
	<ModalHandler type="helpdesk" taskID={3} bind:open={help} addonData={{ lastError: $error.message }} />
{/if}

<style>
	.error {
		border: 2px solid var(--color-danger);
	}
	.trace {
		font-family: monospace;
	}
</style>
