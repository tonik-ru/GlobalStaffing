<script lang="ts">
	import { Input, Label, ToggleSwitch, Dropdown } from '$lib/services/elements';
	import { Regex } from '$lib/services/utilities/regex';
	import { SettingsInterface } from '../services';

	$: disabled = $SettingsInterface.data.userData.id && $SettingsInterface.data.userData.id !== -1 ? true : false;
</script>

{#if $SettingsInterface && $SettingsInterface.data.userData}
	<div id="inviteUser">
		<div class="row mb-1">
			<div class="col-4 mt-2">
				<Label text="Email Address *" className="align-middle" />
			</div>
			<div class="col-8">
				<Input type="email" size="sm" required bind:value={$SettingsInterface.data.userData.emailAddress} {disabled} />
			</div>
		</div>

		<div class="row mb-1">
			<div class="col-4 mt-2">
				<Label text="First Name *" className="align-middle" />
			</div>
			<div class="col-8">
				<Input type="text" size="sm" required bind:value={$SettingsInterface.data.userData.firstName} {disabled} preventPattern={Regex.firstLastName()} />
			</div>
		</div>

		<div class="row mb-1">
			<div class="col-4 mt-2">
				<Label text="Last Name" className="align-middle" />
			</div>
			<div class="col-8">
				<Input type="text" size="sm" bind:value={$SettingsInterface.data.userData.lastName} {disabled} preventPattern={Regex.firstLastName()} />
			</div>
		</div>
		{#if $SettingsInterface.data.userData.username}
			<div class="row mb-1">
				<div class="col-4 mt-2">
					<Label text="Username" className="align-middle" />
				</div>
				<div class="col-8">
					<Input type="text" size="sm" bind:value={$SettingsInterface.data.userData.username} {disabled} />
				</div>
			</div>
		{/if}
		{#if $SettingsInterface.data.userData.id}
			<div class="row mb-1">
				<div class="col-4 mt-2">
					<Label text="ID" className="align-middle" />
				</div>
				<div class="col-8">
					<Input type="text" size="sm" bind:value={$SettingsInterface.data.userData.id} {disabled} />
				</div>
			</div>
		{/if}

		{#if !$SettingsInterface.data.userData.id || $SettingsInterface.data.userData.id == -1}
			<div class="row mb-1">
				<div class="col-4 mt-3">
					<Label text="Invite Expires After" className="align-middle" />
				</div>
				<div class="col-8">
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

		<h6 class="mb-3">User Permissions</h6>

		{#each $SettingsInterface.data.userData.Permissions as permission}
			<div class="row mb-1">
				<div class="col-4">
					<Label text={`${permission.label}:`} className="align-middle" />
				</div>
				<div class="col-8">
					<ToggleSwitch bind:checked={permission.value} />
				</div>
			</div>
		{/each}
		<span class="text-muted fs90 db mb-2 mt-2 t-i"> Note: permission changes will take effect after the user logs in again.</span>
		<br />
	</div>
{/if}
