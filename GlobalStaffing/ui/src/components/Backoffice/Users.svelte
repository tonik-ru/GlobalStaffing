<script>
	import { Dropdown, Input, Button, Daterange, ToggleSwitch, Label } from '../../services/elements';
	import { onMount } from 'svelte';
	import { BackofficeInterface, Backoffice } from './services';

	let core = new Backoffice();

	onMount(async () => {});
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Users</h4>

	<div id="bo_getUsers" class="p-4">
		<div class="row g-3 mb-4">
			<div class="col-12 col-md-3">
				<Input label="Name" bind:value={$BackofficeInterface.name} />
			</div>
			<div class="col-12 col-md-3">
				<Input label="Phone" bind:value={$BackofficeInterface.phone} />
			</div>
			<div class="col-12 col-md-3">
				<Input type="email" label="Email" bind:value={$BackofficeInterface.email} />
			</div>
			<div class="col-12 col-md-3">
				<Daterange label="Registered Date Range" bind:startDate={$BackofficeInterface.registerFrom} bind:endDate={$BackofficeInterface.registerTo} />
			</div>
			<div class="col-12 col-md-3">
				<div class="d-flex flex-row gap-4">
					<div class="">
						<Label text="Disabled User" />
						<ToggleSwitch bind:checked={$BackofficeInterface.blocked} />
					</div>
					<div class="">
						<Label text="Active User" />
						<ToggleSwitch bind:checked={$BackofficeInterface.active} />
					</div>
				</div>
			</div>
		</div>
		<div class="row g-2">
			<div class="col-12">
				<Button text="Search" size="lg btn-w2" validate="bo_getUsers" on:submit={() => core.getUsers()} />
			</div>
		</div>
	</div>
</div>
