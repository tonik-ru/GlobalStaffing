<script lang="ts">
	import Data from '../services/utilities/data';

	let settings;
	let menus;
	let data = new Data();
	const headerInit = async () => {
		settings = await data.get("sessionSettings");
		menus = await data.get("bbMenus");
		if (!menus && settings.isLoggedIn) {
			menus = await data.download("sessionSettings", {menu:true}, {storageName:"bbMenus", scope:"headerMenu"});
			menus = menus["headerMenu"]
		}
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