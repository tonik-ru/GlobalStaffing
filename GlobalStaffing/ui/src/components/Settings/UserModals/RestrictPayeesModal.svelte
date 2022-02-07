<script>
  import {Checkbox, Table} from '../../../services/elements';
  import Scrollbar from 'smooth-scrollbar';
  import { onDestroy, onMount } from 'svelte';

  export let profiles = [];

  onMount(() => {
    let scrollBarDOM = document.querySelector('#my-scrollbar');
    if(scrollBarDOM){
      Scrollbar.init(scrollBarDOM, {
        alwaysShowTracks: true,
        damping: 0.1
      });
    }

  });

  onDestroy(() => {
      Scrollbar.destroy();
  });

</script>

  <div class="scroll-content maxH_4 overflow-hidden" id='my-scrollbar'>
    <Table tiny mobileColumnsIndex="0,1">
      <thead>
        <tr>
          <th>Restriced</th>
          <th>Payee</th>
          <th>Type</th>
        </tr>
      </thead>
      <tbody>
        {#if profiles.length}
          {#each profiles as profile}
            <tr>
              <td><Checkbox className=''/></td>
              <td>{profile.name}</td>
              <td>{profile.type}</td>
            </tr>
          {/each}
        {/if}
    
      </tbody>
    
    </Table>
  </div>
  <div class="scrollbar-track scrollbar-track-y">
      <div class="scrollbar-thumb scrollbar-thumb-y"></div>
  </div>
