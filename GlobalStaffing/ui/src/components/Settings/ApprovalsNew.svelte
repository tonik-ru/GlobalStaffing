<script lang="ts">
	import {accountInformation} from '../../services/utilities/stores'
	import _ from '../../services/utilities/languages';
	import { scale } from 'svelte/transition';
	import ApprovalsLoader from '../loaders/ApprovalsLoader.svelte';
	import {Button, Input, Dropdown, DropdownGroup, Context, Modal} from '../../services/elements';
	import { Approvals, SettingsInterface, rulesData } from './services';
	import { onMount } from 'svelte';
	import Format, {FormatString} from '../../services/utilities/format';

	let coreApprovals = new Approvals;

	let NewRule = false;
	let isEdit = false;
	/* Form Values */	

	let appID = "-1";
	let toID ="";
	let fromID = "";
	let triggerBy = "";
	let amountFiat = 0;
	let dayInterval = 1;
	let AnyType = [{text: "Any", value: "0", selected: true}];
	let itemConst = "text:name,value:id";
	$: app1a = null;
	$: app2a = null;
	$: app3 = null;
	$: app4 = null;
	$: app5 = null;

	$: toType = "";
	$: toAccountsList = AnyType;
	$: fdef = toType == "2" || toType == "3" ? [{name: "Any", id: "0"}] : [];
	
	let selectableUsers = null;

	// $: selectableUsers = getDataRes != null ? getDataRes["users"] : null;

	$: {
		if (toType == "2") {
			toAccountsList = getDataRes != null ? getDataRes["accounts"] : null;
		} else if (toType == "3") {
			toAccountsList = getDataRes != null ? getDataRes["payees"] : null;
		} else {
			toAccountsList = AnyType;
		}

		
		if (app1a == "" || app1a == "" || app1a == null) {
			app2a = 0;app3 = 0;app4 = 0;app5 = 0;
		} else if (app2a == "0") {
			app3 = 0;app4 = 0;app5 = 0;
		} else if (app3 == "0") {
			app4 = 0;app5 = 0;
		} else if (app4 == "0") {
			app5 = 0;
		}
	}

	async function addRule(){
		appID = "-1";
		toID ="";
		fromID = "";
		triggerBy = "";
		amountFiat = 0;
		dayInterval = 1;
		app1a = null,app2a = 0,app3 = 0,app4 = 0,app5 = 0;
		NewRule = true;
		isEdit = false;
		cVisRules += 1;
	}

	let getDataRes = null;
	let appRules = null;

	const load = async () => {
		await coreApprovals.getRulesData();
		appRules = $SettingsInterface.data.approvalRules;
		getDataRes = $SettingsInterface.data.approvalRules;
	}

	onMount(async() => {
		// load();
		await coreApprovals.getRulesData();
		// appRules = $SettingsInterface.data.approvalRules;
		selectableUsers = $SettingsInterface.data.approvalRules ? $SettingsInterface.data.approvalRules["users"] : null;

	})

	/* Edit App */
	async function editApp(id) {
		console.log(id)
		id = id-1;
		console.log($SettingsInterface.data.approvalRules)
		if ($SettingsInterface.data.approvalRules != null && $SettingsInterface.data.approvalRules.rules[id] != undefined) {
			let d = $SettingsInterface.data.approvalRules.rules[id];
			toType = d.ToType;
			amountFiat = d.AmountFiat;
			appID = d.ID;
			toID = d.ToID;
			fromID = d.FromAccountID;
			triggerBy = d.TriggerBy;
			dayInterval = d.DayInterval;
			app1a = d.ApproveBy1a, app2a = d.ApproveBy2a, app3 = d.ApproveBy3, app4 = d.ApproveBy4, app5 = d.ApproveBy5;
			NewRule = true;	
			isEdit = true;
		}
		
	}

	/* Remove App */
	let OBAppROpen=false;
	let cVisRules;
	const hideApp = (id) => {
		console.log(id)
		document.querySelector(".appRule[data-id='"+id+"']").classList.add("dn-i");
		cVisRules = document.querySelectorAll(".appRule:not(.dn-i)").length;
	}

</script>

{#if !$SettingsInterface.data.approvalRules}
	<ApprovalsLoader width="900" height="120" />
	<ApprovalsLoader width="900" height="120" />
{:else}
	<h5>Custom Outgoin Rules</h5>
	<p>All outgoing payments will require Admin to confirm via SMS</p>
	{#if $accountInformation.isMasterUser || true}
		<Button kind="primary" size="lg" icon="add-plus" text="Add New Rule" onClick="{() => addRule()}"/>
	{/if}
	{#if NewRule}
	<div class="appRuleCont bg-lightgrey p15 b-r mt-3">
			<div class="appRuleCont_i df flex-wrap w100 mb-3">
				<input hidden id="appID" name="id" value={appID}>
				<span class="flex-break mb-2 ha t-6 mb-0">Rule Settings</span>
				<Dropdown settingsPage id="toType" label="To Account Type" disabled={isEdit} hideSelectedFromList bind:selectedValue={toType} items={[
					{text: "Any", value: "0"},
					{text: "Gift Cards", value: "1"},
					{text: "Account", value: "2"},
					{text: "Profile", value: "3" }
				]} />
				<Dropdown settingsPage id="toID" label="To Account" disabled={isEdit} items={toAccountsList} forceDefault={fdef} bind:selectedValue={toID} itemsConstructor="{itemConst}"/>
				<div class="flex-break mb-2"></div>
				<Dropdown search settingsPage id="fromID" label="From Account" disabled={isEdit} items={$SettingsInterface.data.approvalRules["accounts"]} forceDefault={[{name: "Any", id: "0"}]} bind:selectedValue={fromID} itemsConstructor="text:name,value:id"/>
				<Dropdown settingsPage id="triggerBy" label="Trigger By" disabled={isEdit} items={$SettingsInterface.data.approvalRules["users"]} forceDefault={[{firstName: "Any", id: "0"}]} bind:selectedValue={triggerBy} itemsConstructor="text:firstName,value:id"/>
				<div class="flex-break mb-2"></div>
				<Input id="amountFiat" type="text" bind:value={amountFiat} label="Minimum Trigger Amount" format="currency" />
				<Input id="dayInterval" name="dayInterval" type="number" bind:value={dayInterval} label="Day Interval" />
				<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Transfer Approval Order</label></span>
				
				<DropdownGroup className="df flex-wrap w100" sequential="sidApps" sharedItems={selectableUsers} itemsConstructor="text:firstName,value:id">
					<Dropdown settingsPage id="approveBy1a" label="Approval #1" required placeholder="User" className="flex-1 mx5" bind:selectedValue={app1a} hideSelectedFromList forceDefault={[{firstName: "User", id: "0"}]}/>
					<Dropdown settingsPage id="approveBy2a" label="Approval #2" className="flex-1 mx5" disabled={app1a==0 || app1a==null} bind:selectedValue={app2a} hideSelectedFromList forceDefault={[{firstName: "User", id: "0"}]}/>
					<Dropdown settingsPage id="approveBy3" label="Approval #3" className="flex-1 mx5" disabled={app2a==0} bind:selectedValue={app3} hideSelectedFromList forceDefault={[{firstName: "User", id: "0"}]}/>
					<Dropdown settingsPage id="approveBy4" label="Approval #4" className="flex-1 mx5" disabled={app3==0} bind:selectedValue={app4} hideSelectedFromList forceDefault={[{firstName: "User", id: "0"}]}/>
					<Dropdown settingsPage id="approveBy5" label="Approval #5" className="flex-1 mx5" disabled={app4==0} bind:selectedValue={app5} hideSelectedFromList forceDefault={[{firstName: "User", id: "0"}]}/>
				</DropdownGroup>
			</div>
			<Button
				text="Save Rule"
				size="lg"
				postURL="usersSaveCustomerApprovalRule"
				postForm='appRuleCont_i'
				successMessage="Approval rule created successfully."
				on:submit={()=>{NewRule = false; load();}}
			/>
			<Button size="lg" text="{_.GetLabel("cancel")}" kind="default" onClick={() => NewRule = false}/>
	</div>
	{/if}

	<!-- Check for exisint approvals rules and show them on screen -->
	{#if Object.values($SettingsInterface.data.approvalRules["rules"]).length > 0 && !NewRule}
		<h6 class="t-6 mt-4" class:dn-i={cVisRules == 0}>Approval Rules</h6>
		{#each Object.values($SettingsInterface.data.approvalRules["rules"]) as rule,index }
			<div in:scale="{{duration:150 + (index > 10 ? 400 : index*100) , start: 0.95}}" class="appRule df flex-wrap w100 bg-white p15 b-r mt-2 shadow_m" data-id="{rule['id']}">
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Triggered by:</label>
					<!-- <span class="fs90">{rule['TriggerBy']['name']}</span> -->
					<span class="fs90">{rule['TriggerByName'] || 'Any'}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">From:</label>
					<!-- <span class="fs90">{rule['fromAccountID']['name']}</span> -->
					<span class="fs90">{rule['FromAccountName'] || 'Any'}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">To:</label>
					<!-- <span class="fs90">{rule['To']['name']}</span> -->
					<span class="fs90">{rule['ToName'] || 'Any'}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Amount:</label>
					<!-- <span class="fs90">{rule['amountFiat']}</span> -->
					<!-- <span class="fs90">{FormatString.Currency(rule['AmountFiat']) }</span> -->
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Day Interval::</label>
					<!-- <span class="fs90">{rule['dayInterval']}</span> -->
					<span class="fs90">{rule['DayInterval']}</span>
				</div>

				{#if $accountInformation.isMasterUser || true}
					<div class="wa">
						<Context settingsPage items={[
							{text: "Edit", value: rule["ID"], onClick:()=>{editApp(rule["ID"])} },
							{text: "Remove", value: rule["ID"], onClick: ()=>{OBAppROpen=true; appID=rule["ID"]} }
						]}/>
					</div>
				{/if}
				
				<div class="flex-break"></div>
				<div class="flex-1 df w100 mt-1">
					<span class="flex-1 w100">
						<span class="apprule-prei"><svg class="icon-payees"><use xlink:href="/ui/src/content/icons/icons.svg#icon-payees"></use></svg></span>
						{#if typeof rule['ApproveBy1a'] != "undefined" && rule['ApproveBy1aName'] != ""}
							<span class="apprule-usern">{ rule['ApproveBy1aName']}</span>
						{/if}
						{#if typeof rule['ApproveBy2a'] != "undefined" && rule['ApproveBy2aName'] != ""}
							<span class="apprule-usern">{ rule['ApproveBy2aName']}</span>
						{/if}
						{#if typeof rule['ApproveBy3'] != "undefined" && rule['ApproveBy3Name'] != ""}
							<span class="apprule-usern">{ rule['ApproveBy3Name']}</span>
						{/if}
						{#if typeof rule['ApproveBy4'] != "undefined" && rule['ApproveBy4Name'] != ""}
							<span class="apprule-usern">{ rule['ApproveBy4Name']}</span>
						{/if}
						{#if typeof rule['ApproveBy5'] != "undefined" && rule['ApproveBy5Name'] != ""}
							<span class="apprule-usern">{ rule['ApproveBy5Name']}</span>
						{/if}
					</span>
				</div>

			</div>
		{/each}
	{/if}

	{#if OBAppROpen}
	<Modal
		bind:open={OBAppROpen}
		on:submit={()=> hideApp(appID)}
		keepOpen = {false}
		title="Are you sure?"
		text="You are about to remove the approval rule."
		kind="danger"
		icon=""
		widget
		actionText="Remove"
		postURL="usersSaveCustomerApprovalRule"
		postData="{{id:appID}}"
	/>
	{/if}
{/if}

