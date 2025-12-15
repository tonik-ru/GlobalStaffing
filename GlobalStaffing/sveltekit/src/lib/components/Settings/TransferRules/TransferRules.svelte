<script lang="ts" context="module">
	import { TransferRules } from './services';
	import { eTransferRuleType } from '$lib/services/misc/types';
	import { protectGenericClickableElements } from '$lib/services/utilities/general';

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

	$: rules = $TransferRulesInterface.rules as tGetTransferRulesResponse[];

	$: if ($TransferRulesInterface.rules && $TransferRulesInterface.ui.viewRules) {
		rules = $TransferRulesInterface.viewRules;
	}

	onMount(async () => {
		await TransferRulesClass.createAppsDictionary();
		rules = await TransferRulesClass.getTransferRules();

		if ($TransferRulesInterface.ui.viewRules) {
			rules = $TransferRulesInterface.viewRules;
		}

		isMounted = true;
		console.log($TransferRulesInterface);
	});
</script>

{#if isMounted && !$TransferRulesInterface.ui.loading}
	<div class="flex flex-col gap-2">
		{#if !rules.length}
			<span>No active auto transfer rules.</span>
		{:else}
			{#each rules as rule}
				<Ticket
					onClick={(node) => {
						if (protectGenericClickableElements(node)) TransferRulesClass.viewRule(rule.id);
					}}
					selectable
				>
					{#if rule.isPause || String(rule.approveDate).startsWith('000')}
						<span class="t-6 text-muted fs80 lh-1 mb-1 flex items-center gap-1">
							<SvgIcon icon="warning-black" size={12} />
							INACTIVE
							{#if String(rule.approveDate).startsWith('000')}
								- PENDING ADMIN APPROVAL
							{/if}
						</span>
					{/if}
					<div class="row relative items-start">
						<div class="col-md-4 mb-xl-0 col-12 mb-3 flex flex-col" class:opacity-50={rule.isPause || String(rule.approveDate).startsWith('000')}>
							<!-- <span class="fs80 text-muted lh-1 mb-1">Rule</span> -->

							<span class="fs85 lh-1 flex flex-col gap-1">
								{#if rule.typeID === eTransferRuleType.MaintainBalance}
									<span class="t-6 mb-1">Maintain a Minimum Balance</span>
									<span class="fs90">Target Balance: {FormatString.Currency(rule.minBalanceFiat)}</span>
									<span class="fs90">Transfer Amount: {FormatString.Currency(rule.transferAmountFiat)}</span>
								{:else if rule.typeID === eTransferRuleType.AutoForwardDust}
									<span class="t-6 mb-1">Keep a Zero Balance</span>
									{#if rule.maxBalanceFiat > 0}
										<span class="fs90">
											Trigger Balance: {FormatString.Currency(rule.maxBalanceFiat)}
										</span>
									{/if}
								{:else if rule.typeID === eTransferRuleType.AutoForwardPartial}
									<span class="t-6 mb-1">Distribute by Amount</span>
									<span class="fs90">
										Trigger Balance:
										{#if rule.maxBalanceFiat > 0}
											{FormatString.Currency(rule.maxBalanceFiat)}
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
								<span class="fs80 lh-sm">Invoice Note: {rule.invoiceLine}</span>
							{/if}
						</div>

						<div class="col-md-7 as-stretch col-12 flex flex-row" class:opacity-50={rule.isPause || String(rule.approveDate).startsWith('000')}>
							<div class="flex flex-1 flex-col">
								<span class="fs80 text-muted lh-1 mb-1">Source</span>
								<span class="t-6 fs80 lh-sm flex items-center gap-1">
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
							<div class="ac-c br-100 as-c mx-3 flex items-center justify-center p-1" style="width:35px; height:35px; margin-top:-5px">
								<SvgIcon icon="arrow-point-right" size={12} />
							</div>

							<div class="flex flex-1 flex-col">
								<span class="fs80 text-muted lh-1 mb-1">Destination</span>
								<span class="t-6 fs80 lh-sm flex items-center gap-1">
									{#if rule.typeID === eTransferRuleType.MaintainBalance}
										{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]}
											{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]?.displayNameShort}
										{:else}
											<SvgIcon icon="warning-red" size={14} /> Missing Account
										{/if}
									{:else if rule.Distributions?.length > 1}
										Multiple Destinations
									{:else if Array.isArray(rule.Distributions)}
										{#each rule.Distributions as distribution}
											{#if distribution.appGroupID}
												{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]}
													{$TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]?.displayNameShort}
												{:else}
													<SvgIcon icon="warning-red" size={14} /> Missing Account
												{/if}
											{:else if $TransferRulesInterface.dictionary.profilesDict[distribution.profileID]}
												{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.mergedName}
											{:else}
												<SvgIcon icon="warning-red" size={14} /> Missing Destination
											{/if}
										{/each}
									{/if}
								</span>
							</div>
						</div>

						<div class="t-0 actions absolute flex flex-col items-end">
							<Context
								title="Rule ID: {rule.id}"
								items={[
									{ text: 'View', value: 0, onClick: () => TransferRulesClass.viewRule(rule.id) },
									{ text: `${rule.isPause ? 'Unpause' : 'Pause'}`, value: 0, onClick: () => TransferRulesClass.pauseTransferRule(rule) },
									{ text: 'Delete', value: 1, onClick: () => TransferRulesClass.deleteTransferRule(rule.id) }
								]}
								size="xs"
								kind="white"
							/>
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
