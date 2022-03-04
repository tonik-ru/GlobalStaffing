<script lang="ts">
	import { onMount } from "svelte";
	import {SvgIcon, Context, ModalHandler, Input} from "../../../services/elements";
	import _ from '../../../services/utilities/languages';
	import {Settings, SettingsInterface} from '../services';
	import {FormatString} from '../../../services/utilities/format';
	import { device } from '../../../services/utilities/general';

  	let coerSettings = new Settings;

	let openModal = false;
	let deviceData = null;

	onMount(async() => {
		await coerSettings.getDevices();
	});

	const handleRename = (device) => {
		openModal = true;
		deviceData = device;
	}

	const saveDevices = async () => {
		await coerSettings.saveDevices(deviceData);
		await coerSettings.getDevices();
		openModal = false;
		deviceData = null;
	}
	
</script>

<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Devices')}</h5>
  <p>Review devices where you have signed in.</p>

  <div class="row justify-content-center">
    <!-- <div class="col-12"> -->
      {#if $SettingsInterface.data.devices}
        {#each $SettingsInterface.data.devices as deviceInfo}
          <div class="bg-white shadow-ticket m-2 {$device.desktop ? 'col-5-5' : ''} col-11" >
			<!-- style="width: 49% -->
            <div class="d-flex justify-content-between p-4 pb-2">
              <div>
                <SvgIcon className="md" icon="app/devices/{deviceInfo.deviceIcon}" />
                <span class="ms-2">{deviceInfo.deviceName}</span>
              </div>
              <Context items={[
                {text: "Rename", onClick: () => handleRename(deviceInfo)  },
                {text: "Invalidate", onClick: () => coerSettings.invalidateDevice(deviceInfo)  },
              ]} />
        
            </div>
            <div class="row px-4">
              <div class="col-6 ">
                <p class='mb-0 fs11'>Recent Sign in</p>
                <p class="mb-2">{deviceInfo.lastLogin}</p>
                <p class='mb-0 fs11'>Browser</p>
                <p class="mb-2">{deviceInfo.browser}</p>
                <p class="fs11">Location</p>
              </div>
              <div class="col-6">
                <p class='mb-0 fs11'>First Sign in</p>
                <p class="mb-2">{FormatString.Date(deviceInfo.createDate)}</p>
                <p class='mb-0 fs11'>IP Address</p>
                <p class="mb-2">{deviceInfo.ipAddress}</p>
              </div>
            </div>
          </div>
        
        {/each}
      {/if}
    <!-- </div> -->
  </div>

</div>

{#if openModal && deviceData}
  <ModalHandler title="" type="Modal" bind:open={openModal} on:submit={() => saveDevices()} >
    <div class="editModuleBody ptopadd">
      <h3 class="text-center">Device Name</h3>
      <p class="text-center">Please enter a name for this device.</p>
      <div class="popIt_form">
        <div class="fg mb-3 row flex-vm">
          <div class="col-sm-12">
            <Input type="text" placeholder="Name" componentClass="text-center" bind:value={deviceData.deviceName} />
          </div>
        </div>
      </div>
    </div>
  </ModalHandler>
{/if}

{#if $SettingsInterface.states.deviceInvalidated }
	<ModalHandler kind="success" text="Device Invalidated" on:close={() => coerSettings.getDevices() } bind:open={$SettingsInterface.states.deviceInvalidated} />

{/if}


<style>
  .fs11{
    font-size: 11px;
  }

  .col-5-5{
	width: 48%;
  }
</style>