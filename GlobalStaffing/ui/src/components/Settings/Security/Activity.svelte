<script lang="ts">
  import { onMount } from "svelte";
  import _ from '../../../services/utilities/languages';
  import {Table, SvgIcon} from "../../../services/elements";
  import {Settings, SettingsInterface} from '../services';
  import {FormatString} from '../../../services/utilities/format';

  let coerSettings = new Settings;

  onMount(async() => {
    await coerSettings.getEventLog();
  });

</script>
  
<div class="bg-white">
  <h5 class='my-4'>{_.GetLabel('Recent Activity')}</h5>
  <Table tiny id="activityTable" mobileColumnsIndex="0,1,2">
    <thead>
      <tr>
        <th>Date</th>          
        <th>Customer</th>
        <th>User</th>
        <th>Type</th>
        <th>Detail</th>
        <th>Score</th>
      </tr>
    </thead>
    {#if $SettingsInterface && $SettingsInterface.data.activities}
    <tbody>
      {#each $SettingsInterface.data.activities as item}
        <tr class="gridRow">
          <td>{ FormatString.Date(item.dt, true)}</td>
          <td>{item.name}</td>
          <td>{item.createBy}</td>
          <td>{item.type}</td>
          <td>{item.detail}</td>
          <td>{item.score}
            {#if item.reasons}
              <SvgIcon data-tip={item.reasons.join('\n\r') } icon="help-circled" className="text-muted-light" size={16} />
            {/if}
		      </td>   
        </tr>
      {/each}
    </tbody>
    {/if}
  </Table>
</div>
  