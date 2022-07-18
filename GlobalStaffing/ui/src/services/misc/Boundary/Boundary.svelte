<script>
	import { isProduction } from '../../utilities/general';
	import { Button, ModalHandler } from '../../elements';

	export let error = null;
	export let onError = null;
	export let silent = false;

	$: if ($error && onError) onError($error);
	let help = false;
</script>

{#if $error}
	{#if !silent}
		<div class="error bg-danger p-3 b-r text-white d-flex w100 flex-column gap-2 text-center">
			<b>{!isProduction ? $error.message : 'Problem loading data'}</b>
			{#if isProduction}
				<Button kind="default round" className="btn-w2 AlignCenter" size="md" text="Contact Support" icon="helpdesk" onClick={() => (help = !help)} />
			{/if}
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

{#if help}
	<ModalHandler type="helpdesk" taskID={3} bind:open={help} addonData={{ lastError: $error.message }} />
{/if}

<style>
	.trace {
		font-family: monospace;
	}
</style>
