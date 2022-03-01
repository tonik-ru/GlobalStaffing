<script>
	import {Button, Tabs} from '../../services/elements';
	import GatewayActivity from './Gateway/GatewayActivity.svelte';
	import GatewayFeeSettings from './Gateway/GatewayFeeSettings.svelte';
	import GatewaySettings from './Gateway/GatewaySettings.svelte';

	let activeComponent = 'Activity'; 

</script>
	<div class="bg-white shadow-ticket">
		<h4 class="p30">Gateway</h4>
		
		<Tabs 
		  sub
		  tabs={[
				  {name: 'Activity', title: 'Activity'}, 
				  {name: 'Settings', title: 'Settings'},
				  {name: 'Fee Settings', title: 'FeeSettings' }, 
				]} 
		  bind:activeComponent
		/>
		
		<div class="px-4 pb-4">
		  {#if activeComponent == 'Activity'}
			  <GatewayActivity/>
		  {/if}
	  
		  {#if activeComponent == 'Settings'}
			<GatewaySettings />
		  {/if}
		  
		  {#if activeComponent == 'Fee Settings'}
			<GatewayFeeSettings />
		  {/if}
		</div>
	  </div>
	