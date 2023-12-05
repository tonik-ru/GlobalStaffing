<script lang="ts" context="module">
	import { onMount } from 'svelte';
	import { TransferRules } from './services';
	import { eTransferRuleType } from '$lib/services/misc/types';
	import Modal from '$lib/components/elements/Modal.svelte';

	const core = new TransferRules();

	export const newTransferRule = async () => {
		await core.newTransferRule();
	};
</script>

<script lang="ts">
	import { TransferRulesInterface } from './services';
	import { Ticket, SvgIcon, Context, Dropdown, Input, Label, ToggleButton, TicketsGroup, Button, Progress } from '$lib/services/elements';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { eTransferRulesMode } from './services';

	let isMounted = false;
	onMount(async () => {
		await core.createAppsDictionary();
		await core.getTransferRules();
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
				<Ticket>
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
								{:else if rule.typeID === eTransferRuleType.AutoForwardSplit}
									<span class="t-6 mb-1">Distribute by Percentage</span>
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
						<div class="p-a d-flex flex-column t-0 actions ai-e"><Context items={[{ text: 'Delete', value: 1, onClick: () => core.deleteTransferRule(rule.id) }]} size="xs" kind="white" /></div>
					</div>
				</Ticket>
			{/each}
		{/if}
	</div>
{:else}
	<ActivityLoader />
{/if}

{#if $TransferRulesInterface.ui.addRule}
	<Modal
		bind:open={$TransferRulesInterface.ui.addRule}
		kind="crystal"
		title="New Auto Transfer Rule"
		width={650}
		on:close={() => core.clearAddRuleScreen()}
		actionText="Create"
		validate="newAutoRules"
		on:submit={() => core.saveTransferRule()}
		keepOpen={true}
	>
		<div class="row" id="newAutoRules">
			<div class="col-12">
				<Label text="Rule Type" />
				<!-- <ToggleButton nav className="AlignCenter" iconPosition="left" iconSize={18} items={$TransferRulesInterface.ui.modes} bind:selectedValue={$TransferRulesInterface.ui.mode} /> -->
				<TicketsGroup group="rule" bind:value={$TransferRulesInterface.ui.mode} className="d-flex flex-column gap-3" on:select={() => core.handleMode()}>
					{#each $TransferRulesInterface.ui.modes as mode}
						<div class="d-flex gap-4 ai-c">
							<Ticket value={mode.value} group="rule" className="flex-1" selectable bind:groupSelectedValue={$TransferRulesInterface.ui.mode}>
								<div class="d-flex ai-c jc-s gap-2">
									<span class="">
										<SvgIcon icon="split" size={14} />
									</span>
									<span class="t-6">
										{mode.text}
									</span>
								</div>
							</Ticket>
							<span class="fs80 flex-12">
								{mode.description}
							</span>
						</div>
					{/each}
				</TicketsGroup>
			</div>
			{#if $TransferRulesInterface.ui.mode}
				<div class="col-12 mt-2">
					<div class="mt-4 bt-1 pt-4 d-block w-100" />
				</div>

				<div class="col-12">
					<Dropdown
						required
						search
						group="rules"
						accounts={$accountsIncludingSub}
						placeholder="Select Source Wallet"
						className="mb-4"
						label="Source *"
						itemsConstructor="text:displayNameShort,value:id,value2:GroupID"
						bind:selectedValue={$TransferRulesInterface.ui.sourceID}
						bind:selectedValue2={$TransferRulesInterface.ui.sourceGroupID}
					/>
				</div>
				<!-- {#if $TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage}
					<div class="col-12">
						<Input label="Transfer Amount *" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
					</div>
				{/if} -->
				<div class="col-12">
					<Label text={$TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage ? 'Destinations Distribution *' : 'Destination *'} />
					{#if $TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage}
						{#key $TransferRulesInterface.ui._distributionsCount}
							{#each $TransferRulesInterface.ui.Distributions as distribution, i}
								<div class="d-flex mb-1 gap-1">
									<Dropdown
										className="wfc w20"
										items={[
											{ text: 'Account', value: 1 },
											{ text: 'Profile', value: 2 }
										]}
										bind:selectedValue={distribution._destinationType}
										on:select={() => {
											distribution.appGroupID = undefined;
											distribution.profileID = undefined;
										}}
									/>
									{#if distribution._destinationType === 1}
										<Dropdown
											required
											search
											placeholder="Select Destination Wallet"
											accounts={$accountsIncludingSub}
											className="flex-1"
											itemsConstructor="text:displayNameShort,value:GroupID"
											bind:selectedValue={distribution.appGroupID}
										/>
									{:else}
										<Dropdown
											required
											search
											placeholder="Select Destination Profile"
											items={$TransferRulesInterface.dictionary.profiles}
											className="flex-1"
											itemsConstructor="text:name,value:id"
											itemAddonSubText="toAddress"
											bind:selectedValue={distribution.profileID}
										/>
									{/if}

									{#if $TransferRulesInterface.ui._distributionsCount > 1}
										<Input
											placeholder="Amount"
											className="w14"
											componentClass="t-6"
											format="%"
											disabled={$TransferRulesInterface.ui.Distributions.length === 1}
											max={100}
											min={0}
											bind:valueUnmasked={distribution.percentage}
											onInput={() => core.checkDistributionPercentages(true)}
										/>
									{/if}
									{#if i > 0}
										<Button kind="default" className="text-danger" icon="trash-o" onClick={() => core.removeDistribution(i)} style="width:45px" />
									{/if}
									{#if i === 0 && $TransferRulesInterface.ui._distributionsCount > 1}
										<div class="d-block" style="width:45px;" />
									{/if}
								</div>
							{/each}

							<Button text="Add Another Distribution" kind="default" className="round mt-3" size="xs" icon="add-plus" onClick={() => core.addDistribution()} />
							{#if $TransferRulesInterface.ui._distributionsCount > 1}
								<div class="p-1 b-1 br-100 mt-2 mb-2">
									<Progress
										animated={false}
										height={5}
										required
										minRequiredAmount={100}
										progress={$TransferRulesInterface.ui._totalPercentage}
										kind={$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100 ? 'danger' : 'success'}
									/>
								</div>
								<div class="d-block fs90 t-6 mb-2" class:text-danger={$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100}>
									{$TransferRulesInterface.ui._totalPercentage} of 100% allocated. {$TransferRulesInterface.ui._totalPercentage < 100 || $TransferRulesInterface.ui._totalPercentage > 100
										? 'Total allocated must equal a 100%.'
										: ''}
								</div>
							{/if}
						{/key}
						<div class="col-12 mt-2 mb-0">
							<div class="mt-4 bt-1 pt-4 d-block w-100" />
						</div>
					{:else}
						<Dropdown
							required
							search
							group="rules"
							placeholder="Select Destination Wallet"
							accounts={$accountsIncludingSub}
							className="flex-1 mb-4"
							itemsConstructor="text:displayNameShort,value:id,value2:GroupID"
							bind:selectedValue={$TransferRulesInterface.ui.destinationID}
							bind:selectedValue2={$TransferRulesInterface.ui.destinationGroupID}
						/>
					{/if}
				</div>

				{#if $TransferRulesInterface.ui.mode === eTransferRulesMode.MaintainBalance}
					<div class="col-12">
						<Input label="Target Balance *" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.minBalanceFiat} selectAll />
					</div>
					<div class="col-12">
						<Input label="Transfer Amount" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
					</div>
				{:else if $TransferRulesInterface.ui.mode === eTransferRulesMode.DistributeByPercentage}
					{#key $TransferRulesInterface.ui._distributionsCount}
						<div class="col-12">
							<Label
								text="Trigger Balance {$TransferRulesInterface.ui._distributionsCount === 1 ? '' : ''}"
								subText={$TransferRulesInterface.ui._distributionsCount > 1
									? 'The trigger balance can be set only when there is a single distribution.'
									: 'The trigger balance is a minumum balance reached to trigger the transfer.'}
							/>
							<Input disabled={$TransferRulesInterface.ui._distributionsCount > 1} className="mb-4" format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.maxBalanceFiat} selectAll />
						</div>
						<div class="col-12">
							<Label
								text="Transfer Amount {$TransferRulesInterface.ui._distributionsCount === 1 ? '' : ''}"
								subText={$TransferRulesInterface.ui._distributionsCount > 1
									? 'The transfer amount can be set only when there is a single distribution.'
									: 'A specified amount to be transferred, likely leaving some balance in the source account.'}
							/>
							<Input disabled={$TransferRulesInterface.ui._distributionsCount > 1} className="mb-4" format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
						</div>
					{/key}
				{/if}
				{#if $TransferRulesInterface.ui.mode !== eTransferRulesMode.MaintainBalance}
					<div class="col-12">
						<Input label="Invoice Description. Leave blank if invoice is not required." bind:value={$TransferRulesInterface.ui.invoiceLine} />
					</div>
				{/if}
			{/if}
		</div>
	</Modal>
{/if}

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
