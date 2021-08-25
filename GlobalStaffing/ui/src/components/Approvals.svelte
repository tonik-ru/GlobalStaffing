<script lang="ts">
	import * as Approvals from '../services/approvals';
	import Dropdown from './elements/Dropdown.svelte';
    import DropdownGroup from './elements/DropdownGroup.svelte';
	import Input from './elements/Input.svelte';
	import Button from './elements/Button.svelte'
	import WalletLoader from './loaders/WalletLoader.svelte';
	import _ from '../services/utilities/languages';
	import Context from './elements/Context.svelte';

	let NewRule = false;

	/* To Account and To Type Dropdowns Extra Data Parse */
	$: obj = [];
	$: ApprovalRules = Approvals.Load();
	$: ApprovalRules.then(res => obj = res);
	$: toType = "";
	let AnyType = [{text: "Any", value: "0", selected: true}];
	let itemConst =  "";
	$: toAccountsList = AnyType;
	$: fdef = toType == "2" || toType == "3" ? [{name: "Any", id: "0"}] : [];
	$: if (toType == "2") {
		toAccountsList = obj["accounts"];
		itemConst = "text:name,value:id";
	} else if (toType == "3") {
		toAccountsList = obj["payees"];
		itemConst = "text:name,value:id";
	}
	 else {
		toAccountsList = AnyType;
	}
	/* End */
	/* Handle Approval Users Selections */
	let el_app1a,el_app2a,el_app3,el_app4,el_app5; 
	let app1a = null, app2a = null, app3 = null, app4 = null, app5 = null;
	$: {app1a; app2a; app3; app4; app5};
	$: selectableUsers = obj["users"];
	// $: if (app1a != "0" && app1a != "" && selectableUsers != undefined) {
	// 	setTimeout(function(){

	// 		//selectableUsers[14].hidden = true;
	// 	},1500)
	// }
	// $: if (selectableUsers != undefined && app1a != undefined) {
	// 	Object.keys(selectableUsers).some(r=>{
	// 		// if (Object.values({app1a, app2a, app3, app4, app5}).includes(parseInt(r))) {
	// 		// 	selectableUsers[r].hidden = true;
	// 		// }
	// 	})
	// 	console.log(selectableUsers)
	// 	//selectableUsers = Object.fromEntries(Object.entries(selectableUsers).filter(([k,v]) => k!=app1a));
	// }
	/* End*/

</script>

<!-- {_.GetLabel("pay")}
{_.GetLabel("settings")} -->


<h5>Custom Outgoin Rules</h5>
<p>All outgoing payments will require Admin to confirm via SMS</p>
<Button kind="primary" size="lg" text="Add a Rule" onclick="{() => NewRule = !NewRule}"/>

{#await ApprovalRules}
	<WalletLoader width={"400"} />
{:then data}
	{#if NewRule}
	<div class="appRuleCont bg-lightgrey p15 b-r mt-3">
		<div class="appRuleCont_i df flex-wrap w100 mb-3">
			<input hidden id="appID" name="id" value="-1">
			<span class="flex-break mb-2 ha t-6 mb-0">Rule Settings</span>
			<Dropdown id="appType" name="toType" label="To Account Type" bind:selectedValue={toType} addHiddenControl items={[
				{text: "Any", value: "0"},
				{text: "Gift Cards", value: "1", selected:true },
				{text: "Account", value: "2" },
				{text: "Profile", value: "3" }
			]} />
			<Dropdown id="appTo" name="appTo" label="To Account" addHiddenControl items={toAccountsList} forceDefault={fdef} itemsConstructor="{itemConst}"/>
			<div class="flex-break mb-2"></div>
			<Dropdown id="appFrom" name="appFrom" label="From Account" addHiddenControl items={data.accounts} forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
			<Dropdown id="appTriggerUser" name="appTriggerUser" label="Trigger By" addHiddenControl items={data.users} placeholder="Select User" forceDefault={[{name: "Any", id: "0"}]} itemsConstructor="text:name,value:id"/>
			<div class="flex-break mb-2"></div>
			<Input id="amountFiat" name="amountFiat" type="text" value="0" label="Trigger Amount" format="currency" />
			<Input id="dayInterval" name="dayInterval" type="number" value="1" label="Day Interval" />
			<span class="flex-break mb-2 ha"><label for="u" class="t-6 mb-0 mt-3">Transfer Approval Order</label></span>
			
			<DropdownGroup className="df flex-wrap w100">
				<Dropdown id="appUser1a" name="appUser1a" label="Approval #1" className="flex-1 mx5" bind:selectedValue={app1a} bind:this={el_app1a} addHiddenControl items={selectableUsers} hideSelectedFromList forceDefault={[{name: "User", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<Dropdown id="appUser2a" name="appUser2a" label="Approval #2" className="flex-1 mx5" bind:selectedValue={app2a} bind:this={el_app2a} addHiddenControl hideSelectedFromList items={selectableUsers} forceDefault={[{name: "User", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<Dropdown id="appUser3" name="appUser3" label="Approval #3" className="flex-1 mx5" bind:selectedValue={app3} bind:this={el_app3} addHiddenControl hideSelectedFromList items={selectableUsers} forceDefault={[{name: "User", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<Dropdown id="appUser4" name="appUser4" label="Approval #4" className="flex-1 mx5" bind:selectedValue={app4} bind:this={el_app4} addHiddenControl hideSelectedFromList items={selectableUsers} forceDefault={[{name: "User", id: "0"}]} itemsConstructor="text:name,value:id"/>
				<Dropdown id="appUser5" name="appUser5" label="Approval #5" className="flex-1 mx5" bind:selectedValue={app5} bind:this={el_app5} addHiddenControl hideSelectedFromList items={selectableUsers} forceDefault={[{name: "User", id: "0"}]} itemsConstructor="text:name,value:id"/>
			</DropdownGroup>
		</div>
		<Button text="Save Rule" />
		<Button text="{_.GetLabel("cancel")}" kind="default" onclick={() => NewRule = false}/>
	</div>
	{/if}

	<!-- Check for exisint approvals rules and show them on screen -->
	{#if Object.values(data.rules).length > 0 && !NewRule}
		<h6 class="t-6 mt-4">Approval Rules</h6>
		{#each Object.values(data.rules) as rule }
			<!-- <li>Component {rule['name'] }</li> -->
			<div class="appRule df flex-wrap w100 bg-white p15 b-r b-1 mt-2">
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
						{text: "Edit", value: "1" },
						{text: "Remove", value: "0" }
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
{:catch error}
	<div class="alert alert-danger test123">Problem loading Approvals Component.</div>
{/await}