<script lang="ts">
	import { goto } from '$app/navigation';
	import { Modal, Link } from '$lib/services/elements';
	import { TransferRulesInterface } from './services';
	import TransferRules from './TransferRules.svelte';
</script>

{#if $TransferRulesInterface.ui.viewRules}
	<Modal bind:open={$TransferRulesInterface.ui.viewRules} kind="crystal" width={750} title="Auto Transfer Rules" hidePrimaryButton closeButtonText="Close">
		<TransferRules />
		<div class="text-center mt-3">
			<span class="text-sm">
				To add multiple rules, go to <Link className="t-6" href="/settings/transferrules">Advanced Settings</Link>
			</span>
		</div>
	</Modal>
{/if}
