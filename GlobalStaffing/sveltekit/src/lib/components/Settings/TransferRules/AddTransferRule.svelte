<script lang="ts">
	import { Modal, Label, TicketsGroup, Ticket, SvgIcon, Dropdown, Button, Input, Progress } from '$lib/services/elements';
	import { TransferRulesInterface } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { eTransferRulesMode } from './services';
	import { AuthCheck } from '$lib/services/elements';
	import AddEditTransferRuleContent from './AddEditTransferRuleContent.svelte';
</script>

{#if $TransferRulesInterface.ui.addRule}
	<Modal
		bind:open={$TransferRulesInterface.ui.addRule}
		kind="crystal"
		title="New Auto Transfer Rule"
		width={650}
		on:close={() => TransferRulesClass.clearAddRuleScreen()}
		actionText="Create"
		validate="newAutoRules"
		on:submit={() => TransferRulesClass.saveTransferRule()}
		keepOpen={true}
	>
		<AddEditTransferRuleContent />
	</Modal>
{:else if $TransferRulesInterface.ui.editRule}
	<Modal
		bind:open={$TransferRulesInterface.ui.editRule}
		kind="crystal"
		title="Edit Auto Transfer Rule"
		width={650}
		on:close={() => TransferRulesClass.clearAddRuleScreen()}
		actionText="Save"
		validate="newAutoRules"
		on:submit={() => TransferRulesClass.saveTransferRule(false, true)}
		keepOpen={true}
	>
		<AddEditTransferRuleContent />
	</Modal>
{/if}

{#if $TransferRulesInterface.ui.openAuth}
	<AuthCheck bind:open={$TransferRulesInterface.ui.openAuth} bind:data={$TransferRulesInterface.ui.authentication} on:submit={() => TransferRulesClass.saveTransferRule(true)} />
{/if}
