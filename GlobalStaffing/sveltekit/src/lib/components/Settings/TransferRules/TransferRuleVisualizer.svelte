<script lang="ts">
	import { Modal, Label, TicketsGroup, Ticket, SvgIcon, Dropdown, Button, Input, Progress } from '$lib/services/elements';
	import { permissions } from '$lib/services/utilities/permissions';
	import { onMount } from 'svelte';
	import { TransferRulesInterface, TransferRules } from './services';
	import { TransferRulesClass } from './TransferRules.svelte';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import { eTransferRulesMode } from './services';
	import { eFrequency, eTransferRuleType } from '$lib/services/misc/types';
	import { FormatString } from '$lib/services/utilities/format';
	import ToggleSwitch from '$lib/components/elements/ToggleSwitch.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import AccountDetails from '$components/Dashboard/AccountDetails.svelte';
	import { AccountsInterface } from '$components/Dashboard/services';

	export let id: number = 0;

	let isMounted = false;
	$: rule = $TransferRulesInterface.viewRule;
	onMount(async () => {
		if (id > 0) {
			await handleViewTransferRule(id);
			rule = $TransferRulesInterface.viewRule;
		}
		isMounted = true;
	});

	const handleViewTransferRule = async (id: number) => {
		const transferRules = new TransferRules();
		await transferRules.createAppsDictionary();
		await transferRules.viewRule(id, true, false);
	};

	function updateLineHeight(node, height) {
		const path = node.querySelector('svg')?.querySelector('.cls-1');
		path?.setAttribute('d', `m1,0v${height}.73c0,19.44,15.9,35.34,35.34,35.34h2.46`);
		return {
			destroy() {}
		};
	}

	const accountDetails = (id, findByGroupID = false) => {
		let detailedAccount: iAccountView3;
		if (findByGroupID) {
			detailedAccount = $accountsIncludingSub.find((i) => i.GroupID === id) as iAccountView3;
		} else {
			detailedAccount = $accountsIncludingSub.find((i) => i.id === id) as iAccountView3;
		}
		if (detailedAccount) {
			$AccountsInterface.objects.details = true;
			$AccountsInterface.objects.detailsData = detailedAccount;
		}
	};
</script>

{#if isMounted}
	{#if rule && rule.typeID}
		<div class="d-flex flex-column">
			<div class="d-flex flex-column bg-default-dotted p-3 b-r">
				<!-- <span class="fs80 text-muted lh-1 mb-1">Rule</span> -->
				<div class="lh-sm d-flex flex-column gap-1 bg-white p-3 b-r ss fs95">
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
				</div>

				<div class="d-flex mt-3 b-r flex-column ai-s position-relative ns">
					<div class="d-flex flex-row ai-c jc-between w100 mb-2 text-neutral lh-1">
						<span class="fs90 t-6">Transfer Rule Visualizer</span>
						<span class="fs80 userselect-text t-5">Rule ID: <span class="userselect-text">{rule.id}</span></span>
					</div>
					<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
						<span class="fs70 text-muted">Source Account</span>
						<span
							class="bbLink text-underline"
							on:click={() => accountDetails(rule.appGroupID, true)}
							on:keyup={(e) => {
								if (e.key === 'Enter') accountDetails(rule.appGroupID, true);
							}}
							role="button"
							tabindex="0">{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.appGroupID]?.displayNameShort}</span
						>
					</div>

					{#if rule.typeID !== eTransferRuleType.MaintainBalance}
						{#if rule.Distributions && rule.Distributions.length}
							{#each rule.Distributions as distribution, i}
								<div class="d-flex ai-e jc-e {i > 0 ? 'mt-2' : ''}">
									<div use:updateLineHeight={i === 0 ? 19 : 78} class="ms-3">
										<svg width="30" height={i === 0 ? '80' : '120'} xmlns="http://www.w3.org/2000/svg" style={i === 0 ? '' : 'position:relative; margin-top:-139px'}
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
										<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">{distribution.percentage} %</div>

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

										<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
											<span class="fs70 text-muted">Destination {distribution.profileID > 0 ? '(Profile)' : '(Internal Wallet)'}</span>
											{#if distribution.profileID > 0}
												<span class="">{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.name}</span>
												<!-- {#if $TransferRulesInterface.dictionary?.profilesDict[distribution.profileID]?.blockchainExternalURL}
												<span class="bbLink text-underline">{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.name}</span>
											{:else}
												<span class="">{$TransferRulesInterface.dictionary.profilesDict[distribution.profileID]?.name}</span>
											{/if} -->
											{:else}
												<span
													class="bbLink text-underline"
													on:click={() => accountDetails(distribution.appGroupID, true)}
													on:keyup={(e) => {
														if (e.key === 'Enter') accountDetails(distribution.appGroupID, true);
													}}
													role="button"
													tabindex="0">{$TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.appGroupID]?.displayNameShort}</span
												>
											{/if}
										</div>
									</div>
								</div>
							{/each}
						{/if}
					{:else}
						<div class="d-flex ai-e jc-e">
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
								<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
									<span class="fs70 text-muted">Destination</span>
									<span>{$TransferRulesInterface.dictionary.accountsByGroupIDDict[rule.fundAppGroupID]?.displayNameShort}</span>
								</div>
							</div>
						</div>
					{/if}

					{#if rule.typeID !== eTransferRuleType.AutoForwardDust}
						<div class="d-flex ai-e jc-e mt-4">
							<div class="d-flex flex-row ai-c jc-c gap-2">
								<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
									<span class="fs70 text-muted">Frequency</span>
									<span>{String(eFrequency[rule.frequencyID]).replaceAll(/(?=[A-Z])/g, ' ')}</span>
								</div>
								{#if rule.maxBalanceFiat > 0}
									<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
										<span class="fs70 text-muted">Trigger Balance</span>
										<span>{FormatString.Currency(rule.maxBalanceFiat)}</span>
									</div>
								{/if}
								{#if rule.transferAmountFiat > 0}
									<div class="bg-white b-1 p-2 fs90 b-r ss d-flex flex-column">
										<span class="fs70 text-muted">Transfer Amount</span>
										<span>{FormatString.Currency(rule.transferAmountFiat)}</span>
									</div>
								{/if}
							</div>
						</div>
					{/if}
				</div>
			</div>
		</div>
	{:else}
		<div class="d-flex flex-column w100 gap-3 p-3 bg-default-dotted b-r">
			<div class="lh-sm d-flex flex-column gap-1 bg-white p-3 b-r ss fs95">
				<span class="fs110 t-6 mb-1">Transfer Rule Not Found</span>
				<span class="fs80 text-muted">The transfer rule you are looking for does not exist or belongs to another customer account.</span>
			</div>
		</div>
	{/if}
{:else}
	<div class="d-flex flex-column w100 gap-3 p-3 bg-default-dotted b-r">
		<div class="lh-sm d-flex flex-column gap-1 bg-white p-3 b-r ss fs95">
			<ContentLoader height={12} />
			<ContentLoader height={45} />
		</div>
		<div class="lh-sm d-flex flex-column gap-1 bg-white p-3 b-r ss fs95 w80">
			<ContentLoader height={20} width="80%" className="mt-2" />
			<ContentLoader height={15} width="100%" className="" />
			<ContentLoader height={20} width="60%" className="mt-2" />
			<ContentLoader height={15} width="90%" className="" />
		</div>
	</div>
{/if}
