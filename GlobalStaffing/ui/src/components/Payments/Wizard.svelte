<script lang="ts">
	import { onDestroy, onMount } from "svelte";
	import {SvgIcon,Modal,ToggleButton,Input,Dropdown,SectionReveal, ToggleSwitch, Tip, Button, ModalHandler, Wallets} from "../../services/elements";
	import {accountInformation, publicTokens} from '../../services/utilities/stores';
	import {Payments,PaymentsInterface} from './services';
	import ActivityLoader from '../loaders/ActivityLoader.svelte'

	export let open = false;
	export let data: any = {};

	const payments = new Payments;

	let revealAdvanced = false;

	onMount(async ()=> {
		//payments.init();
	});

	onDestroy(async ()=> {
		payments.resetWizard();
	});

</script>

<svelte:component
	this={Modal}
	bind:open
	title=""
	width="600"
	kind="crystal"
	actionText="{$PaymentsInterface.ui.wizardType == 0 ? "Tranfer" : "Pay"}"
	disabledAction
	centerAlign={false}
	on:submit={()=>payments.pay()}
	on:open={()=>payments.init()}
	>
	<div slot="subtitle" class="mt-2 d-flex w100 flex-column">
		<div class="d-flex i-vc justify-content-center gap-1">
		<div class="d-flex i-vc justify-content-center gap-3">
			<SvgIcon icon="/app/bill-animated" size={80} />
			<div>
			<h5>{$PaymentsInterface.ui.wizardTitle}</h5>
			</div>
		</div>
		</div>
	</div>

	<div class="row g-3">
		<div class="col-12">
			<ToggleButton
				pill
				nav
				className="AlignCenter"
				iconPosition="left"
				iconSize={18}
				items={[
					{text:"Transfer Between Wallets", value:0, icon: "exchange"},
					{text:"Pay Someone", value:1, icon:"bolt"}
					]}
				bind:selectedValue={$PaymentsInterface.ui.wizardType}
				on:select={()=>payments.handleType()}
				/>
		</div>

		{#if $PaymentsInterface.ui.wizardType == 0}
			<div class="col-12">
				<Wallets accounts={$PaymentsInterface.objects.accounts} hideZeroAccounts label="From" bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID}/>
			</div>
			<div class="col-12">
				<Wallets placeholder="Select Destination Wallet" accounts={$PaymentsInterface.objects.accounts} hideAccountById={[$PaymentsInterface.transactionInput.fromAccountID]} label="To" bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}/>
			</div>
		{/if}

	</div>
</svelte:component>


{#if $PaymentsInterface.objects.modal.open}
<ModalHandler
	open={$PaymentsInterface.objects.modal.open}
	type={$PaymentsInterface.objects.modal.type ? $PaymentsInterface.objects.modal.type : "success" }
	title={$PaymentsInterface.objects.modal.title}
	text={$PaymentsInterface.objects.modal.text}
	singleAction = {false}
	actionText="Create Another"
	differentiateCloseClick
	on:submit={()=>{payments.resetWizard(); payments.init()}}
	on:clickclose={()=>open = false}
	/>
{/if}