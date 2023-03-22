<script lang="ts">
	import type { LayoutData } from './$types';
	import { permissions } from '../../services/utilities/permissions';
	import Header from '../../components/Header/Header.svelte';

	export let data: LayoutData;
</script>

{#if $permissions.isLoggedIn}
	<Header />
	<slot />
{/if}
