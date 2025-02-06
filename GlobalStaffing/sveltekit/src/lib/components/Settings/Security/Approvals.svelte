<script lang="ts">
	import { eApprovalRuleType } from '$lib/services/misc/types';
	import { accountInformation } from '$lib/services/utilities/stores';
	import _ from '$lib/services/utilities/languages';
	import { scale } from 'svelte/transition';
	import ApprovalsLoader from '../../loaders/ApprovalsLoader.svelte';
	import { Button, Input, Dropdown, Context, ModalHandler, ToggleSwitch, Label, Note } from '$lib/services/elements';
	import { Approvals, Settings, SettingsInterface } from '../services';
	import { onMount } from 'svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { assets } from '$lib/services/utilities/general';
	import AuthCheckModal from '../../modals/AuthCheck.svelte';
	import { get } from 'svelte/store';
	import { device } from '$lib/services/utilities/general';

	let coreApprovals = new Approvals(),
		coreSettings = new Settings(),
		ID = -1,
		itemConst = 'text:name,value:id',
		// toAccountsList = [{ name: 'Any', id: '0', selected: true }],
		/* Remove App */
		AskRemoveRule = false,
		isMounted = false;

	// const selectAccount = () => {
	// 	if ($SettingsInterface.objects.approval.ToType == 2) {
	// 		// type accounts
	// 		$SettingsInterface.data.approvalRules.accounts;
	// 	} else if ($SettingsInterface.objects.approval.ToType == 3) {
	// 		// type profiles
	// 		toAccountsList = $SettingsInterface.data.approvalRules != null ? $SettingsInterface.data.approvalRules['profiles'] : null;
	// 	} else {
	// 		toAccountsList = [{ name: 'Any', id: '0', selected: true }];
	// 	}
	// };

	let rules: any[] = [];
	onMount(async () => {
		await coreApprovals.getRulesData();
		await coreSettings.getNotifications(); // for ConfirmOutgoing
		// refreshRules();
		isMounted = true;
	});

	// const refreshRules = () => {
	// 	if ($SettingsInterface.data.approvalRules) {
	// 		rules = Object.values($SettingsInterface.data.approvalRules['rules']);
	// 	}
	// };

	$: optionalApprovalUsers = {
		1: {
			1: false,
			2: false
		},
		2: {
			1: false,
			2: false
		}
	};

	const addOptionalApprover = (approval) => {
		let userorder = 1;
		if (optionalApprovalUsers[approval][userorder]) {
			userorder = 2;
		}
		optionalApprovalUsers[approval][userorder] = true;
		console.log('%csrclibcomponentsSettingsSecurityApprovals.svelte:63 optionalApprovalUsers', 'color: #007acc;', optionalApprovalUsers);
	};

	const removeOptionalApprover = (approval, userorder) => {
		optionalApprovalUsers[approval][userorder] = false;
		const approvalKey = userorder === 1 ? `${approval}b` : `${approval}c`;
		$SettingsInterface.objects.approval[`ApproveBy${approvalKey}`] = 0;
		$SettingsInterface.objects.approval[`ApproveBy${approvalKey}Email`] = '';
		$SettingsInterface.objects.approval[`ApproveBy${approvalKey}Mobile`] = '';
		$SettingsInterface.objects.approval[`ApproveBy${approvalKey}Name`] = '';
	};

	$: transactionRules = $SettingsInterface.data?.approvalRules?.rules?.filter((rule) => rule.RuleType === eApprovalRuleType.Transaction) ?? [];
	$: walletRules = $SettingsInterface.data?.approvalRules?.rules?.filter((rule) => rule.RuleType === eApprovalRuleType.Wallet) ?? [];
	$: transferRules = $SettingsInterface.data?.approvalRules?.rules?.filter((rule) => rule.RuleType === eApprovalRuleType.TransferRule) ?? [];

	const approvalContextItems = (rule) => {
		return [
			rule.RuleType === eApprovalRuleType.Transaction ? { text: 'Edit', value: rule['ID'], onClick: () => coreApprovals.editApproval(rule) } : null,
			{ text: 'Remove', value: rule['ID'], onClick: () => ((AskRemoveRule = true), (ID = rule.ID)) }
		];
	};
</script>

{#if !$SettingsInterface.data.approvalRules}
	<ApprovalsLoader width="900" height="120" />
	<ApprovalsLoader width="900" height="120" />
{:else if isMounted}
	{#if $accountInformation.isMasterUser}
		<h5 class="">Admin SMS Verifications</h5>
		<p>All outgoing payments will require selected admins to confirm via SMS</p>
		{#if $SettingsInterface.data.notifications}
			<span class="fl me-2">SMS Verifications:</span>
			<ToggleSwitch on:change={() => setTimeout(() => coreSettings.saveNotifications(), 50)} bind:checked={$SettingsInterface.data.notifications.ConfirmOutgoing} />
		{/if}
		<hr class="mt-4" />
		<h5 class="mt-4">Custom Approval Rules</h5>
		<p>Tailored approval workflows for transactions, wallet creation, and auto-transfer rules, ensuring enhanced control and security.</p>
		<div>
			<Button kind="primary" size="md" icon="add-plus" text="Add New Rule" onClick={() => coreApprovals.editApproval()} />
		</div>
	{/if}

	{#if $SettingsInterface.objects.approval && $SettingsInterface.states.approvalForm}
		<div class="appRuleCont bg-lightgrey p15 b-r mt-4">
			<div class="appRuleCont_i d-flex flex-column w100 mb-3 gap-2">
				<input hidden id="ID" name="id" value={ID} />
				<span class="mb-2 ha t-6 mb-0">Rule Settings</span>
				<Dropdown
					id="toRuleType"
					label="Approval Rule Type"
					disabled={$SettingsInterface.states.approvalEdit}
					bind:selectedValue={$SettingsInterface.objects.approval.RuleType}
					items={[
						{ text: 'Transaction Approval', value: eApprovalRuleType.Transaction },
						{ text: 'Wallet Create', value: eApprovalRuleType.Wallet },
						{ text: 'Auto-Transfer Create', value: eApprovalRuleType.TransferRule }
					]}
				/>

				{#if $SettingsInterface.objects.approval.RuleType === eApprovalRuleType.Transaction}
					<Dropdown
						id="toType"
						label="To Account Type"
						disabled={$SettingsInterface.states.approvalEdit}
						hideSelectedFromList
						bind:selectedValue={$SettingsInterface.objects.approval.ToType}
						on:select={() => ($SettingsInterface.objects.approval.ToID = 0)}
						items={[
							{ text: 'Any', value: 0 },
							{ text: 'Gift Cards', value: 1 },
							{ text: 'Account', value: 2 },
							{ text: 'Profile', value: 3 }
						]}
					/>
					<Dropdown
						id="ToID"
						label="To Account"
						disabled={$SettingsInterface.states.approvalEdit}
						items={$SettingsInterface.objects.approval.ToType === 2
							? $SettingsInterface.data.approvalRules.accounts
							: $SettingsInterface.objects.approval.ToType === 3
								? $SettingsInterface.data.approvalRules.profiles
								: [{ name: 'Any', id: 0, selected: true }]}
						bind:selectedValue={$SettingsInterface.objects.approval.ToID}
						forceDefault={[{ name: 'Any', id: 0, selected: true }]}
						itemsConstructor={itemConst}
					/>
					<Dropdown
						search
						id="FromAccountID"
						label="From Account"
						disabled={$SettingsInterface.states.approvalEdit}
						items={$SettingsInterface.data.approvalRules.accounts}
						forceDefault={[{ name: 'Any', id: 0 }]}
						bind:selectedValue={$SettingsInterface.objects.approval.FromAccountID}
						itemsConstructor="text:name,value:id"
					/>

					<Dropdown
						id="TriggerBy"
						label="Trigger By"
						disabled={$SettingsInterface.states.approvalEdit}
						items={$SettingsInterface.data.approvalsTriggerBy}
						forceDefault={[{ firstName: 'Any', id: 0 }]}
						bind:selectedValue={$SettingsInterface.objects.approval.TriggerBy}
						itemsConstructor="text:firstName,value:id"
					/>
					<Input id="AmountFiat" type="text" bind:valueUnmasked={$SettingsInterface.objects.approval.AmountFiat} label="Minimum Trigger Amount" format="currency" />
					<Input id="DayInterval" name="DayInterval" type="number" bind:value={$SettingsInterface.objects.approval.DayInterval} label="Day Interval" />
					<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Transfer Approval Order</label></span>
				{/if}

				{#if $SettingsInterface.objects.approval.RuleType === eApprovalRuleType.Wallet}
					{#if walletRules.length}
						<Note kind="warning" text="Wallet creation approval rule already exists. Only one of this type is allowed." showBackground={false} iconSize={18} className="t-6 mt-2" />
					{/if}
					<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Creating new wallets will require approval by:</label></span>
				{:else if $SettingsInterface.objects.approval.RuleType === eApprovalRuleType.TransferRule}
					{#if transferRules.length}
						<Note kind="warning" text="Auto-transfer creation approval rule already exists. Only one of this type is allowed." showBackground={false} iconSize={18} className="t-6 mt-2" />
					{/if}
					<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Creating new auto-transfer rules will require approval by:</label></span>
				{/if}

				<div class="d-flex flex-{$device.desktop ? 'row' : 'column'} gap-1">
					<div class="d-flex flex-column flex-1">
						<div class="d-flex flex-row ai-c jc-between mb-1">
							<Label text="Approval #1" className="m0 px-0 py-1" />
						</div>
						<Dropdown
							id="approveBy1a"
							itemsConstructor="text:firstName,value:id"
							disabled={$SettingsInterface.states.approvalEdit}
							search
							required
							items={$SettingsInterface.data.approvalRules.users}
							bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy1a}
						/>

						<div class="mt-1 d-flex gap-1 flex-column">
							{#if optionalApprovalUsers[1][1] || ($SettingsInterface.objects.approval.ApproveBy1b && $SettingsInterface.states.approvalEdit)}
								<div class="d-flex gap-1">
									<Dropdown
										id="ApproveBy1b"
										size="sm"
										disabled={$SettingsInterface.states.approvalEdit}
										itemsConstructor="text:firstName,value:id"
										search
										required
										items={$SettingsInterface.data.approvalRules.users}
										bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy1b}
									/>
									<Button disabled={$SettingsInterface.states.approvalEdit} icon="trash-o" size="sm" kind="default" onClick={() => removeOptionalApprover(1, 1)} />
								</div>
							{/if}
							{#if optionalApprovalUsers[1][2] || ($SettingsInterface.objects.approval.ApproveBy1c && $SettingsInterface.states.approvalEdit)}
								<div class="d-flex gap-1">
									<Dropdown
										id="ApproveBy1c"
										size="sm"
										disabled={$SettingsInterface.states.approvalEdit}
										itemsConstructor="text:firstName,value:id"
										search
										required
										items={$SettingsInterface.data.approvalRules.users}
										bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy1c}
									/>
									<Button disabled={$SettingsInterface.states.approvalEdit} icon="trash-o" size="sm" kind="default" onClick={() => removeOptionalApprover(1, 2)} />
								</div>
							{/if}

							{#if optionalApprovalUsers[1][1] === false || optionalApprovalUsers[1][2] === false}
								<Button disabled={$SettingsInterface.states.approvalEdit} icon="add-plus" kind="default" size="xs" iconSize={10} text="Optional Approver" onClick={() => addOptionalApprover(1)} />
							{/if}
						</div>
					</div>
					<div class="d-flex flex-column flex-1">
						<div class="d-flex flex-row ai-c jc-between mb-1">
							<Label text="Approval #2" className="m0 px-0 py-1" />
							{#if $SettingsInterface.objects.approval.ApproveBy2a && $SettingsInterface.objects.approval.ApproveBy2a !== 0}
								<Button
									icon="trash-o"
									kind="transparent"
									disabled={$SettingsInterface.states.approvalEdit}
									className="me-2 p-1"
									iconSize={10}
									size={20}
									data-tip="Unselect User #2"
									onClick={() => {
										$SettingsInterface.objects.approval.ApproveBy2a = 0;
										$SettingsInterface.objects.approval.ApproveBy2aEmail = '';
										$SettingsInterface.objects.approval.ApproveBy2aMobile = '';
										$SettingsInterface.objects.approval.ApproveBy2aName = '';
										removeOptionalApprover(2, 1);
										removeOptionalApprover(2, 2);
										coreApprovals.resetUsers();
									}}
								/>
							{/if}
						</div>
						<Dropdown
							id="approveBy2a"
							itemsConstructor="text:firstName,value:id"
							disabled={$SettingsInterface.states.approvalEdit}
							search
							placeholder="Disabled"
							on:select={() => coreApprovals.resetUsers()}
							bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy2a}
							items={$SettingsInterface.data.approvalRules.users}
							forceDefault={[{ firstName: 'Disabled', id: -1 }]}
						/>

						<div class="mt-1 d-flex gap-1 flex-column">
							{#if optionalApprovalUsers[2][1] || ($SettingsInterface.objects.approval.ApproveBy2b && $SettingsInterface.states.approvalEdit)}
								<div class="d-flex gap-1">
									<Dropdown
										id="ApproveBy2b"
										size="sm"
										disabled={$SettingsInterface.states.approvalEdit}
										itemsConstructor="text:firstName,value:id"
										search
										required
										items={$SettingsInterface.data.approvalRules.users}
										bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy2b}
									/>
									<Button disabled={$SettingsInterface.states.approvalEdit} icon="trash-o" size="sm" kind="default" onClick={() => removeOptionalApprover(2, 1)} />
								</div>
							{/if}
							{#if optionalApprovalUsers[2][2] || ($SettingsInterface.objects.approval.ApproveBy2c && $SettingsInterface.states.approvalEdit)}
								<div class="d-flex gap-1">
									<Dropdown
										id="ApproveBy2c"
										size="sm"
										disabled={$SettingsInterface.states.approvalEdit}
										itemsConstructor="text:firstName,value:id"
										search
										required
										items={$SettingsInterface.data.approvalRules.users}
										bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy2c}
									/>
									<Button disabled={$SettingsInterface.states.approvalEdit} icon="trash-o" size="sm" kind="default" onClick={() => removeOptionalApprover(2, 2)} />
								</div>
							{/if}

							{#if optionalApprovalUsers[2][1] === false || optionalApprovalUsers[2][2] === false}
								<Button disabled={$SettingsInterface.states.approvalEdit} icon="add-plus" kind="default" size="xs" iconSize={10} text="Optional Approver" onClick={() => addOptionalApprover(2)} />
							{/if}
						</div>
					</div>
					<div class="d-flex flex-column flex-1">
						<div class="d-flex flex-row ai-c jc-between mb-1">
							<Label text="Approval #3" className="m0 px-0 py-1" />
							{#if $SettingsInterface.objects.approval.ApproveBy3 && $SettingsInterface.objects.approval.ApproveBy3 !== 0}
								<Button
									icon="trash-o"
									kind="transparent"
									disabled={$SettingsInterface.states.approvalEdit}
									className="me-2 p-1"
									iconSize={10}
									size={20}
									data-tip="Unselect User #3"
									onClick={() => {
										$SettingsInterface.objects.approval.ApproveBy3 = 0;
										coreApprovals.resetUsers();
									}}
								/>
							{/if}
						</div>
						<Dropdown
							id="approveBy3"
							itemsConstructor="text:firstName,value:id"
							disabled={$SettingsInterface.states.approvalEdit}
							search
							placeholder="Disabled"
							on:select={() => coreApprovals.resetUsers()}
							bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy3}
							items={$SettingsInterface.data.approvalRules.users}
							forceDefault={[{ firstName: 'Disabled', id: -1 }]}
						/>
					</div>
					<div class="d-flex flex-column flex-1">
						<div class="d-flex flex-row ai-c jc-between mb-1">
							<Label text="Approval #4" className="m0 px-0 py-1" />
							{#if $SettingsInterface.objects.approval.ApproveBy4 && $SettingsInterface.objects.approval.ApproveBy4 !== 0}
								<Button
									icon="trash-o"
									kind="transparent"
									disabled={$SettingsInterface.states.approvalEdit}
									className="me-2 p-1"
									iconSize={10}
									size={20}
									data-tip="Unselect User #4"
									onClick={() => {
										$SettingsInterface.objects.approval.ApproveBy4 = 0;
										coreApprovals.resetUsers();
									}}
								/>
							{/if}
						</div>
						<Dropdown
							id="approveBy4"
							disabled={$SettingsInterface.states.approvalEdit}
							itemsConstructor="text:firstName,value:id"
							search
							placeholder="Disabled"
							on:select={() => coreApprovals.resetUsers()}
							bind:selectedValue={$SettingsInterface.objects.approval.ApproveBy4}
							items={$SettingsInterface.data.approvalRules.users}
							forceDefault={[{ firstName: 'Disabled', id: -1 }]}
						/>
					</div>
				</div>
			</div>
			<Button text="Save Rule" size="lg" validate="appRuleCont_i" onClick={() => coreApprovals.saveRulesData()} />
			<Button
				size="lg"
				text={_.GetLabel('cancel')}
				kind="default"
				onClick={() => {
					$SettingsInterface.states.approvalForm = false;
					$SettingsInterface.states.approvalEdit = false;
				}}
			/>
		</div>
	{/if}

	<!-- Check for exisint approvals rules and show them on screen -->
	{#if $SettingsInterface.data.approvalRules.rules.length > 0 && !$SettingsInterface.states.approvalForm}
		<div class="bg-default p-3 b-r mt-4">
			<h7 class="t-6 mb-3 mt-0 db p0">Active Custom Approval Rules</h7>

			{#if transactionRules.length > 0}
				<span class=" text-muted t-6 fs90">Transaction Approval Rules</span>

				{#each transactionRules as rule, index}
					<div
						in:scale={{
							duration: 150 + (index > 10 ? 400 : index * 100),
							start: 0.95
						}}
						class="appRule df flex-wrap w100 bg-white p15 b-r mt-2 p-r"
						data-id={rule['id']}
					>
						<div class="flex-1 w100 flex-1">
							<label for="" class="t-6 db mb-0 fs80">Triggered by:</label>
							<span class="fs90">{rule['TriggerByName'] || 'Any'}</span>
						</div>
						<div class="flex-1 w100 flex-1">
							<label for="" class="t-6 db mb-0 fs80">From:</label>
							<span class="fs90">{rule['FromAccountName'] || 'Any'}</span>
						</div>

						<div class="flex-1 w100 flex-1">
							<label for="" class="t-6 db mb-0 fs80">To:</label>
							<span class="fs90">{rule['ToName'] || 'Any'}</span>
						</div>
						{#if $device.mobile}
							<div class="flex-break mb-4"></div>
						{/if}
						<div class="flex-1 w100 flex-1">
							<label for="" class="t-6 db mb-0 fs80">Amount:</label>
							<span class="fs90">{FormatString.Currency(rule['AmountFiat'])}</span>
						</div>
						<div class="flex-1 w100 flex-1">
							<label for="" class="t-6 db mb-0 fs80">Day Interval::</label>
							<span class="fs90">{rule['DayInterval']}</span>
						</div>
						{#if $device.mobile}
							<div class="flex-1"></div>
						{/if}

						{#if $accountInformation.isMasterUser}
							<div class="wa {$device.mobile ? 'p-a l-r me-2' : ''}">
								<Context size="xs" kind="white" items={approvalContextItems(rule)} />
							</div>
						{/if}

						<div class="flex-break" />
						<div class="flex-1 df w100 mt-1 mmt-3">
							<div class="d-flex flex-1 w100 fs80 ai-c jc-s gap-1 mt-1 flex-wrap">
								<span class="nowrap">Approval by:</span>
								<div class="d-flex flex-row ai-c gap-x-1 gap-y-0 flex-wrap">
									{#if typeof rule['ApproveBy1a'] != 'undefined' && rule['ApproveBy1aName'] != ''}
										<div class="d-flex ai-c gap-1 p-1 lh-1">
											<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">1</span>
											<span class="t-6 nowrap">{rule['ApproveBy1aName']}</span>
											{#if rule['ApproveBy1b'] && rule['ApproveBy1bName']}
												<span class="t-4 nowrap">or {rule['ApproveBy1bName']}</span>
											{/if}
											{#if rule['ApproveBy1c'] && rule['ApproveBy1cName']}
												<span class="t-4 nowrap">or {rule['ApproveBy1cName']}</span>
											{/if}
										</div>
									{/if}

									{#if typeof rule['ApproveBy2a'] != 'undefined' && rule['ApproveBy2aName'] != ''}
										<div class="d-flex ai-c gap-1 p-1 lh-1">
											<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">2</span>
											<span class="t-6 nowrap">{rule['ApproveBy2aName']}</span>
											{#if rule['ApproveBy2b'] && rule['ApproveBy2bName']}
												<span class="t-4 nowrap">or {rule['ApproveBy2bName']}</span>
											{/if}
											{#if rule['ApproveBy2c'] && rule['ApproveBy2cName']}
												<span class="t-4 nowrap">or {rule['ApproveBy2cName']}</span>
											{/if}
										</div>
									{/if}
									{#if typeof rule['ApproveBy3'] != 'undefined' && rule['ApproveBy3Name'] != ''}
										<div class="d-flex ai-c gap-1 p-1 lh-1">
											<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">3</span>
											<span class="t-6 nowrap">{rule['ApproveBy3Name']}</span>
										</div>
									{/if}
									{#if typeof rule['ApproveBy4'] != 'undefined' && rule['ApproveBy4Name'] != ''}
										<div class="d-flex ai-c gap-1 p-1 lh-1">
											<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">4</span>
											<span class="t-6 nowrap">{rule['ApproveBy4Name']}</span>
										</div>
									{/if}
									{#if typeof rule['ApproveBy5'] != 'undefined' && rule['ApproveBy5Name'] != ''}
										<div class="d-flex ai-c gap-1 p-1 lh-1">
											<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">5</span>
											<span class="t-6 nowrap">{rule['ApproveBy5Name']}</span>
										</div>
									{/if}
								</div>
							</div>
						</div>
					</div>
				{/each}
			{/if}
			{#if walletRules.length > 0}
				<span class=" text-muted t-6 fs90 mt-3 db">Wallet Create Approval Rule</span>
				{#each walletRules as rule, index}
					<div
						in:scale={{
							duration: 150 + (index > 10 ? 400 : index * 100),
							start: 0.95
						}}
						class="appRule df flex-wrap w100 bg-white p15 b-r mt-2 p-r"
						data-id={rule['id']}
					>
						<div class="d-flex flex-row flex-1 w100 ai-c">
							<div class="flex-1 w100 flex-1">
								<label for="" class="t-6 db mb-0 fs80">New wallets will require approval by:</label>
								<div class="flex-break" />
								<div class="flex-1 df w100 mt-1 mmt-3">
									<div class="d-flex flex-1 w100 fs80 ai-c jc-s gap-1 mt-1 flex-wrap">
										<span class="nowrap">Approval by:</span>
										<div class="d-flex flex-row ai-c gap-x-1 gap-y-0 flex-wrap">
											{#if typeof rule['ApproveBy1a'] != 'undefined' && rule['ApproveBy1aName'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">1</span>
													<span class="t-6 nowrap">{rule['ApproveBy1aName']}</span>
													{#if rule['ApproveBy1b'] && rule['ApproveBy1bName']}
														<span class="t-4 nowrap">or {rule['ApproveBy1bName']}</span>
													{/if}
													{#if rule['ApproveBy1c'] && rule['ApproveBy1cName']}
														<span class="t-4 nowrap">or {rule['ApproveBy1cName']}</span>
													{/if}
												</div>
											{/if}

											{#if typeof rule['ApproveBy2a'] != 'undefined' && rule['ApproveBy2aName'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">2</span>
													<span class="t-6 nowrap">{rule['ApproveBy2aName']}</span>
													{#if rule['ApproveBy2b'] && rule['ApproveBy2bName']}
														<span class="t-4 nowrap">or {rule['ApproveBy2bName']}</span>
													{/if}
													{#if rule['ApproveBy2c'] && rule['ApproveBy2cName']}
														<span class="t-4 nowrap">or {rule['ApproveBy2cName']}</span>
													{/if}
												</div>
											{/if}
											{#if typeof rule['ApproveBy3'] != 'undefined' && rule['ApproveBy3Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">3</span>
													<span class="t-6 nowrap">{rule['ApproveBy3Name']}</span>
												</div>
											{/if}
											{#if typeof rule['ApproveBy4'] != 'undefined' && rule['ApproveBy4Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">4</span>
													<span class="t-6 nowrap">{rule['ApproveBy4Name']}</span>
												</div>
											{/if}
											{#if typeof rule['ApproveBy5'] != 'undefined' && rule['ApproveBy5Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">5</span>
													<span class="t-6 nowrap">{rule['ApproveBy5Name']}</span>
												</div>
											{/if}
										</div>
									</div>
								</div>
							</div>
							{#if $accountInformation.isMasterUser}
								<div class="wa {$device.mobile ? 'p-a l-r me-2' : ''}">
									<Context size="xs" kind="white" items={approvalContextItems(rule)} />
								</div>
							{/if}
						</div>
					</div>
				{/each}
			{/if}

			{#if transferRules.length > 0}
				<span class=" text-muted t-6 fs90 mt-3 db">Transfer Approval Rule</span>
				{#each transferRules as rule, index}
					<div
						in:scale={{
							duration: 150 + (index > 10 ? 400 : index * 100),
							start: 0.95
						}}
						class="appRule df flex-wrap w100 bg-white p15 b-r mt-2 p-r"
						data-id={rule['id']}
					>
						<div class="d-flex flex-row flex-1 w100 ai-c">
							<div class="flex-1 w100 flex-1">
								<label for="" class="t-6 db mb-0 fs80">New auto-transfer rules will require approval by:</label>
								<div class="flex-break" />
								<div class="flex-1 df w100 mt-1 mmt-3">
									<div class="d-flex flex-1 w100 fs80 ai-c jc-s gap-1 mt-1 flex-wrap">
										<span class="nowrap">Approval by:</span>
										<div class="d-flex flex-row ai-c gap-x-1 gap-y-0 flex-wrap">
											{#if typeof rule['ApproveBy1a'] != 'undefined' && rule['ApproveBy1aName'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">1</span>
													<span class="t-6 nowrap">{rule['ApproveBy1aName']}</span>
													{#if rule['ApproveBy1b'] && rule['ApproveBy1bName']}
														<span class="t-4 nowrap">or {rule['ApproveBy1bName']}</span>
													{/if}
													{#if rule['ApproveBy1c'] && rule['ApproveBy1cName']}
														<span class="t-4 nowrap">or {rule['ApproveBy1cName']}</span>
													{/if}
												</div>
											{/if}

											{#if typeof rule['ApproveBy2a'] != 'undefined' && rule['ApproveBy2aName'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">2</span>
													<span class="t-6 nowrap">{rule['ApproveBy2aName']}</span>
													{#if rule['ApproveBy2b'] && rule['ApproveBy2bName']}
														<span class="t-4 nowrap">or {rule['ApproveBy2bName']}</span>
													{/if}
													{#if rule['ApproveBy2c'] && rule['ApproveBy2cName']}
														<span class="t-4 nowrap">or {rule['ApproveBy2cName']}</span>
													{/if}
												</div>
											{/if}
											{#if typeof rule['ApproveBy3'] != 'undefined' && rule['ApproveBy3Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">3</span>
													<span class="t-6 nowrap">{rule['ApproveBy3Name']}</span>
												</div>
											{/if}
											{#if typeof rule['ApproveBy4'] != 'undefined' && rule['ApproveBy4Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">4</span>
													<span class="t-6 nowrap">{rule['ApproveBy4Name']}</span>
												</div>
											{/if}
											{#if typeof rule['ApproveBy5'] != 'undefined' && rule['ApproveBy5Name'] != ''}
												<div class="d-flex ai-c gap-1 p-1 lh-1">
													<span class="lh-1 bg-default p-1 br-100 d-flex ai-c jc-c fs90" style="width:20px; height:20px; ">5</span>
													<span class="t-6 nowrap">{rule['ApproveBy5Name']}</span>
												</div>
											{/if}
										</div>
									</div>
								</div>
							</div>
							{#if $accountInformation.isMasterUser}
								<div class="wa {$device.mobile ? 'p-a l-r me-2' : ''}">
									<Context size="xs" kind="white" items={approvalContextItems(rule)} />
								</div>
							{/if}
						</div>
					</div>
				{/each}
			{/if}
		</div>
	{/if}
{/if}

{#if AskRemoveRule}
	<ModalHandler
		bind:open={AskRemoveRule}
		on:submit={async () => {
			await coreApprovals.getRulesData();
		}}
		keepOpen={false}
		title="Are you sure?"
		text="You are about to remove the approval rule."
		actionKind="danger round"
		actionText="Remove"
		widget
		postURL="saveApprovalRules"
		postJSON={{ ID, status: 4 }}
	/>
{/if}

{#if $SettingsInterface.states.authenticate && $SettingsInterface.data.authentication}
	<AuthCheckModal
		on:close={() => coreSettings.modalClose()}
		bind:open={$SettingsInterface.states.authenticate}
		bind:data={$SettingsInterface.data.authentication}
		on:submit={() => coreSettings.saveNotifications()}
	/>
{/if}
