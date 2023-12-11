<script lang="ts">
	import { Modal } from '$lib/services/elements';
	import { TransferRulesInterface } from './services';
	import TransferRules from './TransferRules.svelte';
</script>

{#if $TransferRulesInterface.ui.viewRules}
	<Modal bind:open={$TransferRulesInterface.ui.viewRules} kind="crystal" width={650} title="Auto Transfer Rules" hidePrimaryButton closeButtonText="Close">
		<TransferRules />
	</Modal>
{/if}
