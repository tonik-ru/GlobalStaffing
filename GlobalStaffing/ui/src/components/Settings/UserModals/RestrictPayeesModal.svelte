<script lang="ts">
  import {Checkbox, Table} from '../../../services/elements';
  import Scrollbar from 'smooth-scrollbar';
  import { onDestroy, onMount } from 'svelte';

  export let profiles:any = [];
  export let ids:any = '';

  let scrollBarDOM:HTMLElement = undefined;
  onMount(() => {
    scrollBarDOM = document.querySelector('#my-scrollbar');
    if(scrollBarDOM){
      Scrollbar.init( scrollBarDOM, {
        alwaysShowTracks: true,
        damping: 0.1
      });
    }

  });

  onDestroy(() => {
      if (scrollBarDOM) {
          Scrollbar.destroy(scrollBarDOM);
      }
  });

  $: {
    // first check if that profile is selected
    ids = profiles.filter(item => item.selected == true );
    // then getting only selected profiles ids
    ids = ids.map(item => item.id).toString();
  }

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
              <td><Checkbox on:checked={() => profile.selected = !profile.selected} /></td>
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
