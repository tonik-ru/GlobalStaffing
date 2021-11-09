<script lang="ts">
	import { downloadSessionSettings } from '../services/utilities/general';

	let settings;
	let menus;
	const headerInit = async () => {
		settings = await downloadSessionSettings({menu:true});
		menus = settings["headerMenu"];
	}
	
	headerInit();

</script>

<!-- <div class="container-fluid">
	{#if menus}
	{#each menus as menu}
		<span>{menu["ID"]}</span>
	{/each}
	{/if}
</div> -->