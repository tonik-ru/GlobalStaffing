<script lang="ts">
	import { Modal, Label, TicketsGroup, Ticket, SvgIcon, Dropdown, Button, Input, Progress } from '$lib/services/elements';
	import { TransferRulesInterface } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { eTransferRulesMode } from './services';
</script>

{#if $TransferRulesInterface.ui.viewRule}
	<Modal
		bind:open={$TransferRulesInterface.ui.viewRule}
		kind="crystal"
		width={650}
		title="Auto Transfer Rule"
		on:close={() => ($TransferRulesInterface.ui.viewRule = false)}
		actionText="Delete Rule"
		actionKind="danger"
		on:submit={() => TransferRulesClass.saveTransferRule()}
	>
		{$TransferRulesInterface.ui.mode}
		asdasdasdas
	</Modal>
{/if}
