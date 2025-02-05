<script lang="ts">
	import type { PageData } from './$types';
	import { Tabs } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { navigationInterface } from '$lib/components/Header/services';
	import { goto } from '$app/navigation';

	export let data: PageData;

	let route;
	const handleTabNav = () => {
		goto(route);
	};
</script>

<Tabs side minimal mobileKind="pages" preselect={$device.desktop ?? false} tabs={$navigationInterface.backofficeMenus.menus} bind:activePath={route} on:select={handleTabNav}></Tabs>
