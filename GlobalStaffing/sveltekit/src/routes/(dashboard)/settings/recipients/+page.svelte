<script lang="ts">
	import type { PageData } from './$types';
	import RecipientsTab from '$lib/components/AddressBook/RecipientsTab.svelte';
	import { device } from '$lib/services/utilities/general';
	import Button from '$lib/components/elements/Button.svelte';

	export let data: PageData;
	data.title = 'Recipients';
</script>

<RecipientsTab />
