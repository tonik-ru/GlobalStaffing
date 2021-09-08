<script lang="ts">
	import * as Approvals from '../services/approvals';
	import Dropdown from './elements/Dropdown.svelte';
    import DropdownGroup from './elements/DropdownGroup.svelte';
	import Input from './elements/Input.svelte';
	import Button from './elements/Button.svelte'
	import WalletLoader from './loaders/WalletLoader.svelte';
	import _ from '../services/utilities/languages';
	import Context from './elements/Context.svelte';
	import {onMount} from 'svelte';

	import OverlayBox from '../components/elements/Overlaybox.svelte'

	let NewRule = false;

	let appRulesLoaded = false; 
	let appRules; 
	let AnyType = [{text: "Any", value: "0", selected: true}];
	let itemConst = "text:name,value:id";

	$: toType = "";
	$: toAccountsList = AnyType;
	$: fdef = toType == "2" || toType == "3" ? [{name: "Any", id: "0"}] : [];
	$: selectableUsers = appRules != undefined ? appRules["users"]: [];
	$: app1a = null;
	$: app2a = null;
	$: app3 = null;
	$: app4 = null;
	$: app5 = null;
	$: if (toType == "2") {
		toAccountsList = appRules["accounts"];
	} else if (toType == "3") {
		toAccountsList = appRules["payees"];
	} else {
		toAccountsList = AnyType;
	}

	$: if (NewRule == true) {
		if (app1a == "0" || app1a == "" || app1a == null) {
			app2a = 0;app3 = 0;app4 = 0;app5 = 0;
		} else if (app2a == "0") {
			app3 = 0;app4 = 0;app5 = 0;
		} else if (app3 == "0") {
			app4 = 0;app5 = 0;
		} else if (app4 == "0") {
			app5 = 0;
		}
	}

	const appRulesLoad = async() => {
		appRules = await Approvals.Load();
		appRulesLoaded = true;
	}


	onMount(async () => {
		appRulesLoad();
	});
	
	// function saveApprovalRule() {
	// 	const form = document.querySelector(".appRuleCont_i");
	// 	let serialized = Serialize(form);
	// 	Approvals.Save(serialized)	
	// }

	/* End*/
	let OBAppROpen=false;
	let appID = null;
	const hideApp = (id) => {
		document.querySelector(".appRule[data-id='"+id+"']").classList.add("dn-i");
	}

</script>

<!-- {_.GetLabel("pay")}
{_.GetLabel("settings")} -->


<h5>Custom Outgoin Rules</h5>
<p>All outgoing payments will require Admin to confirm via SMS</p>
<Button kind="primary" size="lg" text="Add a Rule" onClick="{() => NewRule = !NewRule}"/>




{#if appRulesLoaded}
{#await appRules}
	<WalletLoader width={"400"} />
{:then data}
	{#if NewRule}
	<div class="appRuleCont bg-lightgrey p15 b-r mt-3">
			<div class="appRuleCont_i df flex-wrap w100 mb-3">
				<input hidden id="appID" name="id" value="-1">
				<span class="flex-break mb-2 ha t-6 mb-0">Rule Settings</span>
				<Dropdown id="toType" label="To Account Type" hideSelectedFromList bind:selectedValue={toType} items={[
					{text: "Any", value: "0"},
					{text: "Gift Cards", value: "1"},
					{text: "Account", value: "2" },
					{text: "Profile", value: "3" }
				]} />
				<Dropdown id="toID" label="To Account" items={toAccountsList} forceDefault={fdef} itemsConstructor="{itemConst}"/>
				<div class="flex-break mb-2"></div>
				<Dropdown id="fromID" label="From Account" items={data.accounts} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<Dropdown id="triggerBy" label="Trigger By" items={data.users} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<div class="flex-break mb-2"></div>
				<Input id="amountFiat" type="text" value="0" label="Trigger Amount" format="currency" />
				<Input id="dayInterval" name="dayInterval" type="number" value="1" label="Day Interval" />
				<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Transfer Approval Order</label></span>
				
				<DropdownGroup className="df flex-wrap w100" sequential="sidApps" sharedItems={selectableUsers} itemsConstructor="text:name,value:id">
					<Dropdown id="approveBy1a" label="Approval #1" required placeholder="User" className="flex-1 mx5" bind:selectedValue={app1a} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]}/>
					<Dropdown id="approveBy2a" label="Approval #2" className="flex-1 mx5" disabled={app1a==0 || app1a==null} bind:selectedValue={app2a} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]}/>
					<Dropdown id="approveBy3" label="Approval #3" className="flex-1 mx5" disabled={app2a==0} bind:selectedValue={app3} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]}/>
					<Dropdown id="approveBy4" label="Approval #4" className="flex-1 mx5" disabled={app3==0} bind:selectedValue={app4} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]}/>
					<Dropdown id="approveBy5" label="Approval #5" className="flex-1 mx5" disabled={app4==0} bind:selectedValue={app5} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]}/>
				</DropdownGroup>
			</div>
			<Button
				text="Save Rule"
				postURL="/api/Site/usersSaveCustomerApprovalRule"
				postForm='appRuleCont_i'
				successMessage="Approval rule created successfully."
				on:submit={()=>{NewRule = false;appRulesLoad();}}
			/>
			<Button text="{_.GetLabel("cancel")}" kind="default" onClick={() => NewRule = false}/>
	</div>
	{/if}

	<!-- Check for exisint approvals rules and show them on screen -->
	{#if Object.values(data.rules).length > 0 && !NewRule}
		<h6 class="t-6 mt-4">Approval Rules</h6>
		{#each Object.values(data.rules) as rule }
			<div class="appRule df flex-wrap w100 bg-white p15 b-r b-1 mt-2" data-id="{rule['id']}">
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Triggered by:</label>
					<span class="fs90">{rule['TriggerBy']['name']}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">From:</label>
					<span class="fs90">{rule['fromAccountID']['name']}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">To:</label>
					<span class="fs90">{rule['To']['name']}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Amount:</label>
					<span class="fs90">{rule['amountFiat']}</span>
				</div>
				<div class="flex-1 w100">
					<label for="" class="t-6 db mb-0 fs80">Day Interval::</label>
					<span class="fs90">{rule['dayInterval']}</span>
				</div>

				<div class="wa">
					<Context items={[
						{text: "Edit", value: rule["id"] },
						{text: "Remove", value: rule["id"], onclick: ()=>{OBAppROpen=true; appID=rule["id"]} }
					]}/>
				</div>

				<div class="flex-break"></div>
				<div class="flex-1 df w100 mt-1">
					<span class="flex-1 w100">
						<span class="apprule-prei"><svg class="icon-payees"><use xlink:href="/ui/src/content/icons/icons.svg#icon-payees"></use></svg></span>
						{#if typeof rule['approveBy1'] != "undefined" && rule['approveBy1']['name'] != ""}
							<span class="apprule-usern">{ rule['approveBy1']['name']}</span>
						{/if}
						{#if typeof rule['approveBy2'] != "undefined" && rule['approveBy2']['name'] != ""}
							<span class="apprule-usern">{ rule['approveBy2']['name']}</span>
						{/if}
						{#if typeof rule['approveBy3'] != "undefined" && rule['approveBy3']['name'] != ""}
							<span class="apprule-usern">{ rule['approveBy3']['name']}</span>
						{/if}
						{#if typeof rule['approveBy4'] != "undefined" && rule['approveBy4']['name'] != ""}
							<span class="apprule-usern">{ rule['approveBy4']['name']}</span>
						{/if}
					</span>
				</div>

			</div>
		{/each}
	{/if}

	{#if OBAppROpen}
	<OverlayBox
		bind:open={OBAppROpen}
		on:submit={()=> hideApp(appID)}
		on:open={()=>console.log("open from outside")}
		on:close={()=>console.log("close from outside")}
		title="Are you sure?"
		text="You are about to remove the approval rule."
		kind="danger"
		actionText="Remove"
		postURL="usersSaveCustomerApprovalRule"
		postData="{{id:appID}}"
	/>
	{/if}

{:catch error}
	<div class="alert alert-danger test123">Problem loading Approvals Component.</div>
{/await}
{/if}