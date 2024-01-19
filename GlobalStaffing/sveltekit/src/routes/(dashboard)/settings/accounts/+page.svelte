<script lang="ts">
	import type { PageData } from './$types';
	import ManageAccounts from '$lib/components/Accounts/ManageAccounts.svelte';

	export let data: PageData;
</script>

<ManageAccounts />
