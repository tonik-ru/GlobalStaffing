<script lang="ts">
	import Modal from '$lib/components/elements/Modal.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { TransferRulesInterface } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import TransferRuleVisualizer from './TransferRuleVisualizer.svelte';
	$: rule = $TransferRulesInterface.viewRule;
</script>

{#if $TransferRulesInterface.ui.viewRule}
	<Modal
		bind:open={$TransferRulesInterface.ui.viewRule}
		kind="crystal"
		width={650}
		title="Auto Transfer Rule"
		on:close={() => ($TransferRulesInterface.ui.viewRule = false)}
		actionText="Edit Rule"
		on:submit={() => TransferRulesClass.editTransferRule(rule.id)}
	>
		<TransferRuleVisualizer id={rule.id} />

		<div class="row">
			<div class="col-12 mt-3 flex flex-col gap-2">
				<div class="flex flex-col items-start gap-2">
					<ToggleSwitch
						label="Rule {rule.isPause ? 'Inactive' : 'Active'}"
						disabled={!$permissions.transferRules}
						data-tip={!$permissions.transferRules ? 'Rule is ' + (rule.isPause ? 'Inactive' : 'Active') + '. You do not have permission to change this rule' : ''}
						checked={!rule.isPause}
						on:change={() => TransferRulesClass.pauseTransferRule(rule)}
					/>
				</div>
				<div class="flex flex-col items-start gap-2">
					<Button icon="trash-o" kind="default" size="sm" iconClass="svg-danger" text="Delete Rule" className="btw-w1" onClick={() => TransferRulesClass.deleteTransferRule(rule.id)} />
				</div>
			</div>
		</div>
	</Modal>
{/if}

<style>
	/* .WorkflowConnector {
		stroke: #afb8c1;
		stroke-width: 2px;
		transition: stroke ease-out 0.12s, stroke-width ease-out 0.12s, opacity ease-out 0.12s;
	} */
</style>
