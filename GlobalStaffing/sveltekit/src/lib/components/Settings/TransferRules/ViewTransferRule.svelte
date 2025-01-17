<script lang="ts">
	import { Modal, Label, TicketsGroup, Ticket, SvgIcon, Dropdown, Button, Input, Progress } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { TransferRulesInterface } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { eTransferRulesMode } from './services';
	import { eTransferRuleType } from '$lib/services/misc/types';
	import { FormatString } from '$lib/services/utilities/format';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';

	$: rule = $TransferRulesInterface.viewRule;

	function updateLineHeight(node, height) {
		// Action logic here
		// Use 'height' as the argument and 'node' as the element the action is applied to
		const path = node.querySelector('svg')?.querySelector('.cls-1');
		// Update the `d` attribute of the path
		// This example assumes a vertical line that curves out to the right
		path?.setAttribute('d', `m1,0v${height}.73c0,19.44,15.9,35.34,35.34,35.34h2.46`);
		return {
			destroy() {
				// Cleanup logic here
			}
		};
	}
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
		<div class="row">
			<div class="col-12 d-flex flex-column">
				<!-- <span class="fs80 text-muted lh-1 mb-1">Rule</span> -->
				<span class="lh-sm d-flex flex-column gap-1">
					{#if rule.typeID === eTransferRuleType.MaintainBalance}
						<span class="fs110 t-6 mb-1">Maintain a Minimum Balance</span>
						<span class="">Target Balance: {FormatString.Currency(rule.minBalanceFiat)}</span>
						<span class="">Transfer Amount: {FormatString.Currency(rule.transferAmountFiat)}</span>
					{:else if rule.typeID === eTransferRuleType.AutoForwardDust}
						<span class="fs110 t-6 mb-1">Keep a Zero Balance</span>
					{:else if rule.typeID === eTransferRuleType.AutoForwardPartial}
						<span class="fs110 t-6 mb-1">Distribute by Amount</span>
						<span class="">
							Trigger Balance:
							{#if rule.minBalanceFiat > 0}
								{FormatString.Currency(rule.minBalanceFiat)}
							{:else}
								100% (Dust)
							{/if}
						</span>
						<span class="">Transfer Amount: {FormatString.Currency(rule.transferAmountFiat)}</span>
					{:else if rule.typeID === eTransferRuleType.AutoForwardSplit}
						<span class="fs110 t-6 mb-1">Distribute by Percentage</span>
						<span class="">Transfer Amount: 100% (Dust)</span>
					{/if}
					{#if rule.invoiceLine}
						<span class="">Invoice Note: {rule.invoiceLine}</span>
					{/if}
				</span>
			</div>

			<div class="col-12">
				<div class="d-flex mt-4 bg-default-dotted p-3 b-r flex-column ai-s p-r ns">
					<span class="fs80 p-a" style="top:10px; right:10px;">Rule ID: <span class="userselect-text">{rule.id}</span></span>
					<div class="bg-white b-1 p-3 b-r ss d-flex flex-column">
						<span class="fs70 text-muted">Source Account</span>
						<span>{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]?.displayNameShort}</span>
					</div>

					{#if rule.typeID !== eTransferRuleType.MaintainBalance}
						{#if rule.Distributions && rule.Distributions.length}
							{#each rule.Distributions as distribution, i}
								<div class="d-flex ai-e jc-e {i > 0 ? 'mt-2' : ''}">
									<div use:updateLineHeight={i === 0 ? 11 : 70} class="ms-3">
										<svg width="30" height={i === 0 ? '80' : '120'} xmlns="http://www.w3.org/2000/svg" style={i === 0 ? '' : 'position:relative; margin-top:-146px'}
											><defs
												><style>
													.cls-1 {
														fill: none;
														stroke: #00000025;
														stroke-width: 2px;
													}
												</style></defs
											><path class="cls-1" /></svg
										>
									</div>
									<div class="d-flex flex-row ai-c jc-c">
										<div class="bg-white b-1 p-3 b-r ss d-flex flex-column">{distribution.percentage} %</div>

										<svg id="straightLine" xmlns="http://www.w3.org/2000/svg" width="25" height="2"
											><defs
												><style>
													.cls-1 {
														fill: none;
														stroke: #00000025;
														stroke-width: 2px;
													}
												</style></defs
											><line class="cls-1" y1=".5" x2="28.92" y2=".5" /></svg
										>

										<div class="bg-white b-1 p-3 b-r ss d-flex flex-column">
											<span class="fs70 text-muted">Destination</span>
											{#if distribution.profileID > 0}
												<span>{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.name}</span>
											{:else}
												<span>{$TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]?.displayNameShort}</span>
											{/if}
										</div>
									</div>
								</div>
							{/each}
						{/if}
					{:else}
						<div class="d-flex ai-e jc-e}">
							<div use:updateLineHeight={11} class="ms-3">
								<svg width="30" height={'80'} xmlns="http://www.w3.org/2000/svg"
									><defs
										><style>
											.cls-1 {
												fill: none;
												stroke: #00000025;
												stroke-width: 2px;
											}
										</style></defs
									><path class="cls-1" /></svg
								>
							</div>
							<div class="d-flex flex-row ai-c jc-c">
								<!-- <div class="bg-white b-1 p-3 b-r ss d-flex flex-column">{distribution.percentage} %</div>

							<svg id="straightLine" xmlns="http://www.w3.org/2000/svg" width="25" height="2"
								><defs
									><style>
										.cls-1 {
											fill: none;
											stroke: #00000025;
											stroke-width: 2px;
										}
									</style></defs
								><line class="cls-1" y1=".5" x2="28.92" y2=".5" /></svg
							> -->

								<div class="bg-white b-1 p-3 b-r ss d-flex flex-column">
									<span class="fs70 text-muted">Destination</span>
									<span>{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.fundAppGroupID]?.displayNameShort}</span>
								</div>
							</div>
						</div>
					{/if}
				</div>
			</div>

			<div class="col-12 mt-3 d-flex gap-1 flex-column">
				<div class="d-flex flex-column gap-2 ai-s">
					<ToggleSwitch
						label="Rule {rule.isPause ? 'Inactive' : 'Active'}"
						disabled={!$permissions.transferRules}
						data-tip={!$permissions.transferRules ? 'Rule is ' + (rule.isPause ? 'Inactive' : 'Active') + '. You do not have permission to change this rule' : ''}
						checked={!rule.isPause}
						on:change={() => TransferRulesClass.pauseTransferRule(rule)}
					/>
					<!-- <Button icon="trash-o" kind="default" size="sm" iconClass="svg-danger" text="Delete Rule" className="btw-w1" onClick={() => TransferRulesClass.deleteTransferRule(rule.id)} /> -->
				</div>
				<div class="d-flex flex-column gap-2 ai-s">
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
