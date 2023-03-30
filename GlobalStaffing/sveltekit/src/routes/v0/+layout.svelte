<script lang="ts">
	import type { LayoutData } from './$types';
	import { permissions } from '$lib/services/utilities/permissions';
	import Header from '$lib/components/Header/Header.svelte';

	export let data: LayoutData;
</script>

{#if $permissions.isLoggedIn}
	<Header />
	<slot />
{/if}
