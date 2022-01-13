<script lang="ts">
import { onMount } from "svelte";
import {SvgIcon, Context} from "../../../services/elements";
import _ from '../../../services/utilities/languages';
import {Settings} from '../services';
import {FormatString} from '../../../services/utilities/format';

  let coerSettings = new Settings;
  let devicesData;

  onMount(async() => {
    devicesData = await coerSettings.getDevices();
    devicesData = devicesData.reverse();
  });

</script>

<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Devices')}</h5>
  <p>Review devices where you have signed in.</p>

  <div class="d-flex flex-row flex-wrap" style="">
    <!-- <div class="col-6"> -->
      {#if devicesData}
        {#each devicesData as device}
          <div class="bg-white shadow-ticket m-1" style="width: 49%;" >
          
            <div class="d-flex justify-content-between p-4 pb-2">
              <div>
                <SvgIcon className="md" icon="app/devices/{device.deviceIcon}" />
                <span class="ms-2">{device.deviceName}</span>
              </div>
              <Context items={[
                {text: "Rename", value: 1,  },
                {text: "Invalidate", value: 2, }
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

<style>
  .fs11{
    font-size: 11px;
  }
</style>