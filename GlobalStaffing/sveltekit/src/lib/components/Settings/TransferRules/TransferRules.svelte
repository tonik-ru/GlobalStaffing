<script lang="ts" context="module">
	import { TransferRules } from './services';
	import { eTransferRuleType } from '$lib/services/misc/types';

	export const TransferRulesClass = new TransferRules();

	export const newTransferRule = async () => {
		await TransferRulesClass.newTransferRule();
	};
</script>

<script lang="ts">
	import { onMount } from 'svelte';
	import { TransferRulesInterface } from './services';
	import { Ticket, SvgIcon, Context } from '$lib/services/elements';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import AddTransferRule from './AddTransferRule.svelte';
	import ViewTransferRule from './ViewTransferRule.svelte';

	let isMounted = false;
	onMount(async () => {
		await TransferRulesClass.createAppsDictionary();
		await TransferRulesClass.getTransferRules();
		isMounted = true;
		console.log($TransferRulesInterface);
	});
</script>

{#if isMounted || $TransferRulesInterface.ui.loading}
	<div class="d-flex gap-2 flex-column">
		{#if !$TransferRulesInterface.rules.length}
			<span>No active auto transfer rules.</span>
		{:else}
			{#each $TransferRulesInterface.rules as rule}
				<Ticket onClick={() => TransferRulesClass.viewRule(rule.id)} selectable>
					<div class="row ai-s p-r">
						<div class="col-12 col-xl-4 d-flex flex-column">
							<span class="fs80 text-muted lh-1 mb-1">Rule</span>
							<span class="fs90 lh-1 d-flex flex-column gap-1">
								{#if rule.typeID === eTransferRuleType.MaintainBalance}
									<span class="t-6 mb-1">Maintain a Minimum Balance</span>
									<span class="fs90">Target Balance: {FormatString.Currency(rule.minBalanceFiat)}</span>
									<span class="fs90">Transfer Amount: {FormatString.Currency(rule.transferAmountFiat)}</span>
								{:else if rule.typeID === eTransferRuleType.AutoForwardDust}
									<span class="t-6 mb-1">Keep a Zero Balance</span>
								{:else if rule.typeID === eTransferRuleType.AutoForwardPartial}
									<span class="t-6 mb-1">Distribute by Amount</span>
									<span class="fs90">
										Trigger Balance:
										{#if rule.minBalanceFiat > 0}
											{FormatString.Currency(rule.minBalanceFiat)}
										{:else}
											100% (Dust)
										{/if}
									</span>
									<span class="fs90">Transfer Amount: {FormatString.Currency(rule.transferAmountFiat)}</span>
								{:else if rule.typeID === eTransferRuleType.AutoForwardSplit}
									<span class="t-6 mb-1">Distribute by Percentage</span>
									<span class="fs90">Transfer Amount: 100% (Dust)</span>
								{/if}
							</span>
							{#if rule.invoiceLine}
								<span class="fs80 lh-1">Invoice Note: {rule.invoiceLine}</span>
							{/if}
						</div>

						<div class="col-12 col-xl-7 d-flex flex-row as-stretch">
							<div class="d-flex flex-column flex-1">
								<span class="fs80 text-muted lh-1 mb-1">Source</span>
								<span class="t-6 fs90 lh-sm">
									{#if rule.typeID === eTransferRuleType.MaintainBalance}
										{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.fundAppGroupID]}
											{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.fundAppGroupID]?.displayNameShort}
										{:else}
											<SvgIcon icon="warning-red" size={14} /> Missing Account
										{/if}
									{:else if rule.typeID === eTransferRuleType.AutoForwardDust || rule.typeID === eTransferRuleType.AutoForwardPartial || rule.typeID === eTransferRuleType.AutoForwardSplit}
										{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]}
											{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]?.displayNameShort}
										{:else}
											<SvgIcon icon="warning-red" size={14} /> Missing Account
										{/if}
									{:else if $TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appID]}
										{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appID]?.displayNameShort}
									{:else}
										<SvgIcon icon="warning-red" size={14} /> Missing Account
									{/if}
								</span>
							</div>
							<div class="d-flex ac-c ai-c jc-c bg-default br-100 p-1 mx-3 as-c" style="width:35px; height:35px;">
								<SvgIcon icon="arrow-point-right" size={12} />
							</div>

							<div class="d-flex flex-column flex-1">
								<span class="fs80 text-muted lh-1 mb-1">Destination</span>
								<span class="t-6 fs90 lh-sm">
									{#if rule.typeID === eTransferRuleType.MaintainBalance}
										{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]}
											{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]?.displayNameShort}
										{:else}
											<SvgIcon icon="warning-red" size={14} /> Missing Account
										{/if}
									{:else}
										{#each rule.Distributions as distribution}
											{#if distribution.appGroupID}
												{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]}
													{$TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]?.displayNameShort}
												{:else}
													<SvgIcon icon="warning-red" size={14} /> Missing Account
												{/if}
											{:else if $TransferRulesInterface.dictionary.profilesDict[distribution.profileID]}
												{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.name}
											{:else}
												<SvgIcon icon="warning-red" size={14} /> Missing Destination
											{/if}
										{/each}
									{/if}
								</span>
							</div>
						</div>
						<div class="p-a d-flex flex-column t-0 actions ai-e">
							<Context items={[{ text: 'Delete', value: 1, onClick: () => TransferRulesClass.deleteTransferRule(rule.id) }]} size="xs" kind="white" />
						</div>
					</div>
				</Ticket>
			{/each}
		{/if}
	</div>
{:else}
	<ActivityLoader />
{/if}

<AddTransferRule />
<ViewTransferRule />

<!-- <svg class="WorkflowConnectors" data-targets="action-graph.connectorLines" width="664" height="605" aria-hidden="true" fill="none">
	<path class="WorkflowConnector" data-from="group-_deploy-1_deploy-2_deploy-3_deploy-4" data-to="group-build_-deploy-1-_" fill="none" d="M 260 63 H 316" data-targets="action-graph.paths" />
	<path class="WorkflowConnector" data-from="group-_deploy-1_deploy-2_deploy-3_deploy-4" data-to="group-build_-deploy-1-_" fill="none" d="M 260 63 H 316" data-targets="action-graph.paths" />
	<path
		class="WorkflowConnector"
		data-from="group-_deploy-1_deploy-2_deploy-3_deploy-4"
		data-to="group-build_-deploy-2-_"
		fill="none"
		d="
M 260 63
H 264
C 276 63 288 75 288 87
V 178
C 288 190 300 202 312 202
H 316"
		data-targets="action-graph.paths"
	/>
	<path
		class="WorkflowConnector"
		data-from="group-_deploy-1_deploy-2_deploy-3_deploy-4"
		data-to="group-build_-deploy-3-_"
		fill="none"
		d="
M 260 63
H 264
C 276 63 288 75 288 87
V 318
C 288 330 300 342 312 342
H 316"
		data-targets="action-graph.paths"
	/>
</svg> -->

<style>
	.WorkflowConnector {
		stroke: #afb8c1;
		stroke-width: 2px;
		transition: stroke ease-out 0.12s, stroke-width ease-out 0.12s, opacity ease-out 0.12s;
	}
</style>
