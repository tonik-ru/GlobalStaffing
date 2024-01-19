<script lang="ts">
	import type { PageData } from './$types';
	import RecipientsTab from '$lib/components/AddressBook/RecipientsTab.svelte';

	export let data: PageData;
</script>

<RecipientsTab />
