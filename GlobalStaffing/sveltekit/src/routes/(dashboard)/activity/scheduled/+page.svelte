<script lang="ts">
	import type { PageData } from './$types';
	import Scheduled from '$lib/components/Transactions/Scheduled.svelte';

	export let data: PageData;
</script>

<Scheduled />
