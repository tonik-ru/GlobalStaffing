<script lang="ts">
	import type { LayoutData } from './$types';
	import { permissions } from '$lib/services/utilities/permissions';
	import { device } from '$lib/services/utilities/general';
	import { Tabs } from '$lib/services/elements';
	import { goto } from '$app/navigation';

	export let data: LayoutData;
	let activePath;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="bg-white shadow-ticket msn">
	{#if $device.desktop}
		<h4 class="p-4">Security</h4>
	{/if}

	<Tabs
		sub
		full={false}
		tabs={[
			{ route: '/settings/security/access', routeName: 'access', title: 'Access' },
			{
				route: '/settings/security/approval',
				routeName: 'approval',
				title: 'Approval',
				visibility: $permissions.isMasterUser
			},
			{ route: '/settings/security/devices', routeName: 'devices', title: 'Devices' },
			{ route: '/settings/security/activity', routeName: 'activity', title: 'Activity' }
		]}
		bind:activePath
		on:select={handleTabNav}
	/>

	<div class="px-2 px-md-4 pb-4">
		<slot />
	</div>
</div>
