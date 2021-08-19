<script lang="ts">
	import * as Approvals from '../services/approvals';
    import Dropdown from './elements/Dropdown.svelte';
	import Button from './elements/Button.svelte'
	import WalletLoader from './loaders/WalletLoader.svelte';
	import _ from '../services/utilities/languages';

	const ApprovalRules = Approvals.Load()
	let NewRule = false;

	//console.log(dictLabel("settings"))
	//_.GetLabel("settings");
	//console.log(test)
	//console.log(_.GetLabel("settings"))
</script>

{_.GetLabel("pay")}
{_.GetLabel("settings")}

<h5>Custom Outgoin Rules</h5>
<p>All outgoing payments will require Admin to confirm via SMS</p>
<Button kind="primary" size="lg" text="Add a Rule" onclick="{() => NewRule = !NewRule}"/>

{#if NewRule}
TEST
{/if}

{#await ApprovalRules}
	<WalletLoader width={"400"} />
{:then data}
	<!-- Check for exisint approvals rules and show them on screen -->
	{#if Object.values(data.rules).length > 0}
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