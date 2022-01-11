<script lang="ts">
  import {Button, Context, Table, Tabs} from '../../services/elements';
  let activeComponent = 'History';

</script>

<div class="bg-white p30 shadow-ticket">
  
  <h4 class="py-4">Gas Account</h4>
  <Tabs 
    sub
    tabs={[
            {name: 'History', component: 'History'}, 
            {name: 'Details', component: 'Details'},
          ]} 
    bind:activeComponent={activeComponent}
  />


</div>