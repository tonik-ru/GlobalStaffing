<script lang="ts">
	import _ from '../services/utilities/languages';
	import { scale } from 'svelte/transition';
	import {writable} from 'svelte/store';
	import fetch from '../services/utilities/fetch'
	import ApprovalsLoader from '../components/loaders/ApprovalsLoader.svelte';
	import Dropdown from '../components/elements/Dropdown.svelte';
    import DropdownGroup from '../components/elements/DropdownGroup.svelte';
	// import Input from '../components/elements/Input.svelte';
	// import Button from '../components/elements/Button.svelte'
	import {Button, Input} from '../services/elements';

	import Context from '../components/elements/Context.svelte';
	import OverlayBox from '../components/elements/Overlaybox.svelte'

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
	$: selectableUsers = getDataRes != null ? getDataRes["users"] : null;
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

	/* Load App Data */
	let getData = writable(null);
	let getDataRes = null;
	async function appDataLoad() {
		if ($getData == null) {
			const response = await fetch.POST("/api/Site/usersTransactionApprovalRules", {})
			$getData = await response.json();  
			getDataRes = $getData;
		}
		return $getData;
	}
	let appRules = appDataLoad(); 

	/* Edit App */
	async function editApp(id) {
		if (getDataRes != null && getDataRes.rules[id] != undefined) {
			let d = getDataRes.rules[id];
			amountFiat = d.amountFiat;
			appID = d.id;
			toID = d.To.id;
			fromID = d.fromAccountID.id;
			triggerBy = d.TriggerBy.id;
			dayInterval = d.dayInterval;
			app1a = d.approveBy1.id,app2a = d.approveBy2.id,app3 = d.approveBy3.id,app4 = d.approveBy4.id,app5 = d.approveBy5.id;
			NewRule = true;	
			isEdit = true;
		}
		
	}

	/* Remove App */
	let OBAppROpen=false;
	let cVisRules;
	const hideApp = (id) => {
		document.querySelector(".appRule[data-id='"+id+"']").classList.add("dn-i");
		cVisRules = document.querySelectorAll(".appRule:not(.dn-i)").length;
	}

</script>

<!-- {_.GetLabel("pay")}
{_.GetLabel("settings")} -->



<!-- <button on:click|preventDefault="{()=>appRules = appDataLoad()}">reload</button>
	<button on:click|preventDefault="{()=>$getData=null}">clear api cache</button> -->
{#await appRules}
	<ApprovalsLoader width="900" height="120" />
	<ApprovalsLoader width="900" height="120" />
{:then data}
	<h5>Custom Outgoin Rules</h5>
	<p>All outgoing payments will require Admin to confirm via SMS</p>
	<Button kind="primary" size="lg" text="Add a Rule" onClick="{() => addRule()}"/>
	{#if NewRule}
	<div class="appRuleCont bg-lightgrey p15 b-r mt-3">
			<div class="appRuleCont_i df flex-wrap w100 mb-3">
				<input hidden id="appID" name="id" value={appID}>
				<span class="flex-break mb-2 ha t-6 mb-0">Rule Settings</span>
				<Dropdown id="toType" label="To Account Type" disabled={isEdit} hideSelectedFromList bind:selectedValue={toType} items={[
					{text: "Any", value: "0"},
					{text: "Gift Cards", value: "1"},
					{text: "Account", value: "2"},
					{text: "Profile", value: "3" }
				]} />
				<Dropdown id="toID" label="To Account" disabled={isEdit} items={toAccountsList} forceDefault={fdef} bind:selectedValue={toID} itemsConstructor="{itemConst}"/>
				<div class="flex-break mb-2"></div>
				<Dropdown id="fromID" label="From Account" disabled={isEdit} items={data["accounts"]} forceDefault={[{name: "Any", id: "0"}]} bind:selectedValue={fromID} itemsConstructor="text:name,value:id"/>
				<Dropdown id="triggerBy" label="Trigger By" disabled={isEdit} items={data["users"]} forceDefault={[{name: "Any", id: "0"}]} bind:selectedValue={triggerBy} itemsConstructor="text:name,value:id"/>
				<div class="flex-break mb-2"></div>
				<Input id="amountFiat" type="text" bind:value={amountFiat} label="Trigger Amount" format="currency" />
				<Input id="dayInterval" name="dayInterval" type="number" bind:value={dayInterval} label="Day Interval" />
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
				on:submit={()=>{NewRule = false;$getData=null;appRules = appDataLoad();}}
			/>
			<Button text="{_.GetLabel("cancel")}" kind="default" onClick={() => NewRule = false}/>
	</div>
	{/if}

	<!-- Check for exisint approvals rules and show them on screen -->
	{#if Object.values(data["rules"]).length > 0 && !NewRule}
		<h6 class="t-6 mt-4" class:dn-i={cVisRules == 0}>Approval Rules</h6>
		{#each Object.values(data["rules"]) as rule,index }
			<div in:scale="{{duration:150 + (index > 10 ? 400 : index*100) , start: 0.95}}" class="appRule df flex-wrap w100 bg-white p15 b-r b-1 mt-2" data-id="{rule['id']}">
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
						{text: "Edit", value: rule["id"], onclick:()=>{editApp(rule["id"])} },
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
