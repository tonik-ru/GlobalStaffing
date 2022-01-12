<script lang="ts">
import {SvgIcon, Context} from "../../../services/elements";
import _ from '../../../services/utilities/languages';


</script>

<div class="bg-white">
  <h5 class='my-4'>Devices</h5>
  <p>Review devices where you have signed in.</p>

  <div class="bg-white shadow-ticket" style="width: 50%; height: 220px;">
    
    <div class="d-flex justify-content-between p-4 pb-2">
      <div>
        <SvgIcon className="md" icon="app/devices/windows" />
        <span class="ms-2">Windows 10</span>
      </div>
      <Context items={[
        {text: "Rename", value: 1,  },
        {text: "Invalidate", value: 2, }
      ]} />

    </div>
    <div class="row px-4">
      <div class="col-6 ">
        <p class='mb-0 fs11'>Recent Sign in</p>
        <p class="mb-2">63 days ago</p>
        <p class='mb-0 fs11'>Browser</p>
        <p class="mb-2">Chrome 95</p>
        <p class="fs11">Location</p>
      </div>
      <div class="col-6">
        <p class='mb-0 fs11'>First Sign in</p>
        <p class="mb-2">11/8/2021</p>
        <p class='mb-0 fs11'>IP Address</p>
        <p class="mb-2">127.0.0.1</p>
      </div>
    </div>
  </div>
</div>

<style>
  .fs11{
    font-size: 11px;
  }
</style>