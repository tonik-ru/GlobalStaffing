<script lang="ts">
  import { onDestroy } from "svelte";
	import {SvgIcon,Modal,ToggleButton,Input,Dropdown,SectionReveal, ToggleSwitch, Tip} from "../../services/elements";
  import {publicTokens} from '../../services/utilities/stores';
  import {Accounts,AccountsInterface} from './services'

	export let open = false;
	export let data: any = {};

	const accounts = new Accounts;

	onDestroy(()=> {
    accounts.resetWizard();
  });

	console.log($publicTokens)
</script>

<svelte:component
  this={Modal}
  bind:open
  title=""
  width="600"
  kind="crystal"
  actionText="Create Account"
  centerAlign={false}
>
  <div slot="subtitle" class="mt-2 d-flex w100 flex-column">
    <div class="d-flex i-vc justify-content-center gap-1">
      <div class="d-flex i-vc justify-content-center gap-3">
        <SvgIcon icon="/app/accounts" size={80} />
        <div>
          <h5>New Account</h5>
        </div>
      </div>
    </div>
  </div>

  <div class="row g-3">
    <div class="col-12">
      <ToggleButton spread bind:selectedValue={$AccountsInterface.account.type} items={[
          { text: "Wallet", value: 2 },
          { text: "App/Connector", value: 5, disabled:true },
          { text: "Bank Link", value: 4, disabled:true },
          { text: "Debit Card", value: 6, disabled:true },
        ]}
      />
    </div>
	{#if $AccountsInterface.account.type == 2}
		<div class="col-12">
		<Dropdown required label="New Wallet or Attach Existing?" items={[
			{text: "Create New Wallet", value:"1"},
			{text: "Attach Existing Wallet", value:"2"},
		]} bind:selectedValue={$AccountsInterface.account.createType} />
		</div>
	{/if}
    <div class="col-12">
		<Input label="Name" required />
		<Input label="Name2" required />
		<Input label="Name3" required />
    </div>
	{#if $AccountsInterface.account.type == 2 && $AccountsInterface.account.createType == 1 }
		<div class="col-12">
		<Dropdown coins required placeholder="Select Asset" label="Coin" items={$publicTokens} itemsConstructor="text:coinCode,value:coinCode" bind:selectedValue={$AccountsInterface.account.asset} on:select={()=>accounts.availableNetwork($AccountsInterface.account.asset)} />
		</div>

		{#if $AccountsInterface.objects.availableNetworks && $AccountsInterface.objects.availableNetworks.length > 0}
			<div class="col-12">
			<ToggleButton
				label="Network"
				required
				items={$AccountsInterface.objects.availableNetworks}
			/>
			</div>
		{/if}

		<div class="col-12">
			<ToggleSwitch label="Pin on Dashboard" className="mt-2" bind:checked={$AccountsInterface.account.favorite} />
		</div>

		<SectionReveal>
			
			<div class="row g-3">
				<div class="col-12">
					<ToggleSwitch label="Replenish Gas" bind:checked={$AccountsInterface.account.replenish} />
				</div>
	
				<div class="col-12">
					<ToggleSwitch label="Proxy Wallet" bind:checked={$AccountsInterface.account.proxy} />
				</div>
	
				<div class="col-12">
					<ToggleSwitch label="Threat Monitor" className="mb-2" bind:checked={$AccountsInterface.account.threatMonitor} />
				</div>

				<div class="col-12">
					<Dropdown label="Floating Wallet" items={[
						{text: "Off", value:"-1"},
						{text: "Everyday", value:"1"},
						{text: "Every 3 days", value:"3"},
						{text: "Every 7 days", value:"7"},
						{text: "Every 30 days", value:"30"},
						{text: "Every 60 days", value:"60"},
						{text: "Every 90 days", value:"90"},
					]} bind:selectedValue={$AccountsInterface.account.recreateInterval} />
				</div>
				
				<div class="col-12">
					<Dropdown label="Auto-Forward To Another Account" items={[
						{text: "Off", value:"-1"}
					]} bind:selectedValue={$AccountsInterface.account.forwardID} />
				</div>
			</div>
			
		</SectionReveal>

	{/if}
  </div>
</svelte:component>
