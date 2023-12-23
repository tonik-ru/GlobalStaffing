<script lang="ts">
	import { Input, Label, ToggleSwitch, Dropdown } from '$lib/services/elements';
	import { Regex } from '$lib/services/utilities/regex';
	import { SettingsInterface } from '../services';

	$: disabled = $SettingsInterface.data.userData.id && $SettingsInterface.data.userData.id !== -1 ? true : false;
</script>

{#if $SettingsInterface && $SettingsInterface.data.userData}
	<div id="inviteUser">
		<div class="row mb-3">
			<div class="col-5 mt-2">
				<Label text="Email Address *" className="align-middle" />
			</div>
			<div class="col-7">
				<Input type="email" required bind:value={$SettingsInterface.data.userData.emailAddress} {disabled} />
			</div>
		</div>

		<div class="row mb-3">
			<div class="col-5 mt-2">
				<Label text="First Name *" className="align-middle" />
			</div>
			<div class="col-7">
				<Input type="text" required bind:value={$SettingsInterface.data.userData.firstName} {disabled} preventPattern={Regex.firstLastName()} />
			</div>
		</div>

		<div class="row mb-3">
			<div class="col-5 mt-2">
				<Label text="Last Name" className="align-middle" />
			</div>
			<div class="col-7">
				<Input type="text" bind:value={$SettingsInterface.data.userData.lastName} {disabled} preventPattern={Regex.firstLastName()} />
			</div>
		</div>

		{#if !$SettingsInterface.data.userData.id || $SettingsInterface.data.userData.id == -1}
			<div class="row mb-2">
				<div class="col-5 mt-3">
					<Label text="Invite Expires After" className="align-middle" />
				</div>
				<div class="col-7">
					<Dropdown
						items={[
							{ value: '15', text: '15 min' },
							{ value: '30', text: '30 min' },
							{ value: '60', text: '1 hr' },
							{ value: '120', text: '2 hr' },
							{ value: '180', text: '3 hr' },
							{ value: '1440', text: '1 day' },
							{ value: '2880', text: '2 day' }
						]}
						{disabled}
						bind:selectedValue={$SettingsInterface.data.userData.inviteExpireMin}
					/>
				</div>
			</div>
		{/if}
		<hr />

		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Transfers:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowTransfer} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Profiles:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowProfiles} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Recipients:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowRecipient} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Transactions:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowInvoices} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Users:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowUsers} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Deposits:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowDepositSchedule} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="NFT Assets Admin View:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowNftAssets} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="NFT Assets Admin Edit:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowNftAssetsEdit} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Reports PL:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowReportPL} />
			</div>
		</div>
		<div class="row mb-4">
			<div class="col-5">
				<Label text="Allow Transactions Reports:" className="align-middle" />
			</div>
			<div class="col-7">
				<ToggleSwitch bind:checked={$SettingsInterface.data.userData.allowReportTransactions} />
			</div>
		</div>
		<!-- <div class="row mb-4">
    <div class="col-4">
      <Label text="Allow Internal:" className="align-middle" />
    </div>
    <div class="col-8">
      <ToggleSwitch
        bind:value={$SettingsInterface.data.userData.allowInternalInvoices}
      />
    </div>
  </div> -->
	</div>
{/if}
