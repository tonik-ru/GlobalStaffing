<script lang="ts">
	import type { LayoutData } from './../$types';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Header from '$lib/components/Header/Header.svelte';
	import { page } from '$app/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	export let data: LayoutData;
</script>

{#if $permissions.isLoggedIn}
	<Header wide={false} />
{/if}
<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-0 my-md-4'} flex-1 d-flex flex-column">
	<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
		<slot />
	</div>
</main>
<!-- {:else if isPublicPage}
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{/if} -->
