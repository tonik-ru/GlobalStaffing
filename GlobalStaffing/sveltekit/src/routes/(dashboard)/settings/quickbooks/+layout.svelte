<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs } from '../../../../services/elements';
	import { goto } from '$app/navigation';

	export let data: LayoutData;
	let activePath: string;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<div class="bg-white shadow-ticket msn">
	<h4 class="p-4">Accounting</h4>
	<Tabs
		full={false}
		mobileKind="nav"
		className="mb-3 mb-md-0"
		tabs={[
			{ name: 'Billing', route: '/settings/quickbooks', routeName: 'quickbooks', title: 'Billing' },
			{ name: 'QuickBooks', route: '/settings/quickbooks/config', routeName: 'config', title: 'QuickBooks' }
		]}
		bind:activePath
		on:select={handleTabNav}
	/>
	<div class="p-4">
		<slot />
	</div>
</div>
