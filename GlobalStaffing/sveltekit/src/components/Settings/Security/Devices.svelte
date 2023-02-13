<script lang="ts">
	import { onMount } from 'svelte';
	import { SvgIcon, Context, ModalHandler, Input } from '../../../services/elements';
	import _ from '../../../services/utilities/languages';
	import { Settings, SettingsInterface } from '../services';
	import { FormatString } from '../../../services/utilities/format';
	import { device } from '../../../services/utilities/general';

	let coerSettings = new Settings(),
		openModal = false,
		deviceData: any = null;

	onMount(async () => {
		await coerSettings.getDevices();
	});

	const handleRename = (device: any) => {
		openModal = true;
		deviceData = device;
	};

	const saveDevices = async () => {
		await coerSettings.saveDevices(deviceData);
		await coerSettings.getDevices();
		openModal = false;
		deviceData = null;
	};

	const compare = (a: any, b: any) => {
		if (a.createDate < b.createDate) {
			return -1;
		}
		if (a.createDate > b.createDate) {
			return 1;
		}
		return 0;
	};
</script>

<div class="bg-white">
	<h5 class="my-4">{_.GetLabel('Devices')}</h5>
	<p>Review devices where you have signed in.</p>

	<div class="row ">
		{#if $SettingsInterface.data.devices}
			{#each $SettingsInterface.data.devices.sort(compare).reverse() as deviceInfo}
				<div class="bg-white shadow-ticket msn m-2 {$device.desktop ? 'col-5-5' : ''} col-11">
					<div class="d-flex jc-between p-4 pb-2">
						<div>
							<SvgIcon className="md" icon="app/devices/{deviceInfo.deviceIcon}" />
							<span class="ms-2">{deviceInfo.deviceName}</span>
						</div>
						<Context
							items={[
								{ text: 'Rename', onClick: () => handleRename(deviceInfo) },
								{ text: 'Invalidate', onClick: () => coerSettings.invalidateDevice(deviceInfo) },
							]}
						/>
					</div>
					<div class="row px-4">
						<div class="col-6 ">
							<p class="mb-0 fs11">Recent Sign in</p>
							<p class="mb-2">{deviceInfo.lastLogin}</p>
							<p class="mb-0 fs11">Browser</p>
							<p class="mb-2">{deviceInfo.browser}</p>
							<p class="mb-0 fs11">Location</p>
							<p class="mb-2">{deviceInfo.location}</p>
						</div>
						<div class="col-6">
							<p class="mb-0 fs11">First Sign in</p>
							<p class="mb-2">{FormatString.Date(deviceInfo.createDate)}</p>
							<p class="mb-0 fs11">IP Address</p>
							<p class="mb-2">{deviceInfo.ipAddress}</p>
						</div>
					</div>
				</div>
			{/each}
		{/if}
	</div>
</div>

{#if openModal && deviceData}
	<ModalHandler title="" type="Modal" bind:open={openModal} on:submit={() => saveDevices()}>
		<div class="editModuleBody ptopadd">
			<h3 class="text-center">Device Name</h3>
			<p class="text-center">Please enter a name for this device.</p>
			<div class="popIt_form">
				<div class="fg mb-3 row flex-vm">
					<div class="col-sm-12">
						<Input type="text" maxlength="30" placeholder="Name" componentClass="text-center" bind:value={deviceData.deviceName} />
					</div>
				</div>
			</div>
		</div>
	</ModalHandler>
{/if}

{#if $SettingsInterface.states.deviceInvalidated}
	<ModalHandler type="success" text="Device Invalidated" on:close={() => coerSettings.getDevices()} bind:open={$SettingsInterface.states.deviceInvalidated} />
{/if}

<style>
	.fs11 {
		font-size: 11px;
	}

	.col-5-5 {
		width: 48%;
	}
</style>
