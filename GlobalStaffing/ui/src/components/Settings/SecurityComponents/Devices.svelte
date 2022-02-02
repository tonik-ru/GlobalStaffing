<script lang="ts">
import { onMount } from "svelte";
import {SvgIcon, Context, ModalHandler, Input} from "../../../services/elements";
import _ from '../../../services/utilities/languages';
import {Settings, SettingsInterface} from '../services';
import {FormatString} from '../../../services/utilities/format';

  let coerSettings = new Settings;

  let openModal = false;
  let editDevice = null;
  let invalidateDevice = null;

  onMount(async() => {
    await coerSettings.getDevices();
  });

  const handleRename = (device) => {
    openModal = true;
    editDevice = device;
  }

  const handleInvalidate = async (device) => {
    await coerSettings.invalidateDevice(device);
    openModal = true;
    invalidateDevice = true;
  }

  const saveDevices = async () => {
    await coerSettings.saveDevices(editDevice);
  
    openModal = false;
    editDevice = null;
    await coerSettings.getDevices();
  }
</script>

<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Devices')}</h5>
  <p>Review devices where you have signed in.</p>

  <div class="d-flex flex-row flex-wrap" style="">
    <!-- <div class="col-6"> -->
      {#if $SettingsInterface.data.devices}
        {#each $SettingsInterface.data.devices as device}
          <div class="bg-white shadow-ticket m-1" style="width: 49%;" >
          
            <div class="d-flex justify-content-between p-4 pb-2">
              <div>
                <SvgIcon className="md" icon="app/devices/{device.deviceIcon}" />
                <span class="ms-2">{device.deviceName}</span>
              </div>
              <Context items={[
                {text: "Rename", onClick: () => handleRename(device)  },
                {text: "Invalidate", onClick: () => handleInvalidate(device)  },
              ]} />
        
            </div>
            <div class="row px-4">
              <div class="col-6 ">
                <p class='mb-0 fs11'>Recent Sign in</p>
                <p class="mb-2">{device.lastLogin}</p>
                <p class='mb-0 fs11'>Browser</p>
                <p class="mb-2">{device.browser}</p>
                <p class="fs11">Location</p>
              </div>
              <div class="col-6">
                <p class='mb-0 fs11'>First Sign in</p>
                <p class="mb-2">{FormatString.Date(device.createDate)}</p>
                <p class='mb-0 fs11'>IP Address</p>
                <p class="mb-2">{device.ipAddress}</p>
              </div>
            </div>
          </div>
        
        {/each}
      {/if}
    <!-- </div> -->
  </div>

</div>

{#if openModal && editDevice}
  <ModalHandler title="" type="Modal" bind:open={openModal} on:submit={() => saveDevices()} >
    <div class="editModuleBody ptopadd">
      <h3 class="text-center">Device Name</h3>
      <p class="text-center">Please enter a name for this device.</p>
      <div class="popIt_form">
        <div class="fg mb-3 row flex-vm">
          <div class="col-sm-12">
            <Input type="text" placeholder="Name" componentClass="text-center" bind:value={editDevice.deviceName} />
          </div>
        </div>
      </div>
    </div>
  </ModalHandler>
{/if}

{#if openModal && invalidateDevice}
<ModalHandler kind="success" text="Device Invalidated" bind:open={openModal}>
</ModalHandler>
{/if}


<style>
  .fs11{
    font-size: 11px;
  }
</style>