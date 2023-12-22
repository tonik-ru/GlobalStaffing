<script lang="ts">
	import type { PageData } from '../activity/$types';
	import Access from '$lib/components/Settings/Security/Access.svelte';

	export let data: PageData;
</script>

<Access />
