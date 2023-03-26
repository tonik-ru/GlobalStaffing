<script lang="ts">
	import type { PageData } from './$types';
	import RecipientsTab from '../../../../components/AddressBook/RecipientsTab.svelte';
	import { device } from '../../../../services/utilities/general';
	import Button from '../../../../components/elements/Button.svelte';

	export let data: PageData;
	data.title = 'Recipients';
</script>

<RecipientsTab />
