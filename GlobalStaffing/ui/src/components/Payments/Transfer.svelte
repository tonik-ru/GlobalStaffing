<script type="ts">
    import { onMount } from 'svelte';
    import {SvgIcon,Modal,ToggleButton,Input,Dropdown,SectionReveal, Steps,Step, Tip, Button, ModalHandler, Label} from "../../services/elements";


    export let PaymentsInterface:any = []
    export let payments:any = []
  
    let revealAdvanced= false;

</script>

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
				<Dropdown size="xl" search placeholder="Select Source Wallet" accounts={$PaymentsInterface.objects.fromAccounts} label="From" bind:selectedValue={$PaymentsInterface.transactionInput.fromAccountID} on:select={()=>payments.wizardAccounts(1)}/>
			</div>
			<div class="col-12">
				<Dropdown size="xl" search placeholder="Select Destination Wallet" accounts={$PaymentsInterface.objects.toAccounts} label="To" bind:selectedValue={$PaymentsInterface.transactionInput.toAccountID}/>
			</div>
		{/if}


		<div class="col-12">
			<div>
				<Label text="Amount" />
			</div>
			<Input size="xl" placeholder="Amount" />
		</div>

		<SectionReveal bind:reveal={revealAdvanced}>
			<div class="row g-2">
				<div class="col-6">
					<Dropdown label="Guarantee Rate" />
				</div>
				<div class="col-6">
					<Dropdown label="Transaction Speed" />
				</div>
			</div>
		</SectionReveal>

	</div>