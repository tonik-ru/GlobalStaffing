<script lang="ts">
  import { onMount } from "svelte";
  import _ from '../../../services/utilities/languages';
  import {Table} from "../../../services/elements";
  import {Settings} from '../services';

  let coerSettings = new Settings;

  onMount(async() => {
    // await coerSettings.getEventLog();

  });

  let sample_data = [
    {name: 'A', address: 'address', phone: '121212'},
    {name: 'B', address: 'address', phone: '121212'},
    {name: 'C', address: 'address', phone: '121212'},
    {name: 'D', address: 'address', phone: '121212'},
    {name: 'E', address: 'address', phone: '121212'},
  ]
</script>
  
<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Recent Activity')}</h5>
  <Table tiny id="activityTable" mobileColumnsIndex="0,1">
    <thead>
      <tr>
        <th>Name</th>          
        <th>Address</th>
        <th>Phone</th>
        <th class="action"></th>
      </tr>
    </thead>

    <tbody>
      {#each sample_data as item}
        <tr class="gridRow">
          <td>{item.name}</td>
          <td>{item.address}</td>
          <td>{item.phone}</td>
          <td class="action"></td>

        </tr>
      {/each}
    </tbody>
  </Table>
</div>
  