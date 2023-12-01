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
	import { Ticket, SvgIcon, Context, Dropdown, Input, Label, ToggleButton, TicketsGroup } from '$lib/services/elements';
	import { accountsIncludingSub } from '$lib/services/utilities/stores';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';

	let isMounted = false;
	onMount(async () => {
		await core.createAppsDictionary();
		await core.getTransferRules();
		isMounted = true;
		console.log($TransferRulesInterface);
	});
</script>

{#if isMounted}
	<span class="text-danger t-6">BETA DON'T USE THIS YET!</span>
	<div class="d-flex gap-2 flex-column">
		{#if !$TransferRulesInterface.rules.length}
			<span>No active auto transfer rules.</span>
		{:else}
			{#each $TransferRulesInterface.rules as rule}
				<Ticket>
					<div class="row ai-c">
						<div class="col-4 d-flex flex-column">
							<span class="fs80 text-muted lh-1 mb-1">Rule Type</span>
							<span class="t-6 fs90 lh-1">
								{#if rule.typeID === eTransferRuleType.MaintainBalance}
									Maintain a Minimum Balance
								{:else if rule.typeID === eTransferRuleType.AutoForwardDust}
									Keep a Zero Balance
								{:else if rule.typeID === eTransferRuleType.AutoForwardPartial}
									Keep a Balance
								{:else if rule.typeID === eTransferRuleType.AutoForwardSplit}
									Distribute by Percentage
								{/if}
							</span>
						</div>
						<div class="col-7 d-flex flex-row ai-c jc-c ac-c">
							<div class="d-flex flex-column flex-1">
								<span class="fs80 text-muted lh-1 mb-1">Source</span>
								<span class="t-6 fs90 lh-sm">
									{#if $TransferRulesInterface.dictionary.accountsDict[rule.appID]}
										{$TransferRulesInterface.dictionary.accountsDict[rule.appID]?.displayNameShort}
									{:else}
										<SvgIcon icon="warning-red" size={14} /> Missing Account
									{/if}
								</span>
							</div>
							<div class="d-flex ac-c ai-c jc-c bg-default br-100 p-1 mx-3" style="width:35px; height:35px;">
								<SvgIcon icon="arrow-point-right" size={12} />
							</div>
							<div class="d-flex flex-column flex-1">
								<span class="fs80 text-muted lh-1 mb-1">Destination</span>
								<span class="t-6 fs90 lh-sm">
									{#each rule.Distributions as distribution}
										{#if distribution.AppGroupID}
											{#if $TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.AppGroupID]}
												{$TransferRulesInterface.dictionary.accountsByGroupIDDict[distribution.AppGroupID]?.displayNameShort}
											{:else}
												<SvgIcon icon="warning-red" size={14} /> Missing Account
											{/if}
										{:else if $TransferRulesInterface.dictionary.profilesDict[distribution.ProfileID]}
											{$TransferRulesInterface.dictionary.profilesDict[distribution.ProfileID]?.name}
										{:else}
											<SvgIcon icon="warning-red" size={14} /> Missing Destination
										{/if}
									{/each}
								</span>
							</div>
						</div>
						<div class="col-1 d-flex flex-column ms-auto actions ai-e"><Context items={[{ text: 'Delete', value: 1 }]} size="xs" kind="white" /></div>

						{#if rule.invoiceLine}
							<div class="col-12">
								<span class="fs80 lh-1">Invoice Note: {rule.invoiceLine}</span>
							</div>
						{/if}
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
	>
		<div class="row" id="newAutoRules">
			<div class="col-12">
				<Label text="Rule Type" />
				<!-- <ToggleButton nav className="AlignCenter" iconPosition="left" iconSize={18} items={$TransferRulesInterface.ui.modes} bind:selectedValue={$TransferRulesInterface.ui.mode} /> -->
				<TicketsGroup group="rule" bind:value={$TransferRulesInterface.ui.mode} className="d-flex flex-column gap-3">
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
				<div class="col-12">
					<Label text="Destination *" />
					<Dropdown
						required
						search
						group="rules"
						placeholder="Select Destination Wallet"
						accounts={$accountsIncludingSub}
						className="mb-4"
						itemsConstructor="text:displayNameShort,value:id,value2:GroupID"
						bind:selectedValue={$TransferRulesInterface.ui.destinationID}
						bind:selectedValue2={$TransferRulesInterface.ui.destinationGroupID}
					/>
				</div>
				<div class="col-12">
					<Input label="Target Balance *" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.targetBalance} selectAll />
				</div>
				<div class="col-12">
					<Input label="Transfer Amount" className="mb-4" required format="currency" bind:valueUnmasked={$TransferRulesInterface.ui.transferAmountFiat} selectAll />
				</div>
				<div class="col-12">
					<Input label="Invoice Note" bind:value={$TransferRulesInterface.ui.invoiceNote} />
				</div>
			{/if}
		</div>
	</Modal>
{/if}
