<script lang="ts">
	import type { PageData } from './$types';
	import Credits from '../../../components/Transactions/Credits.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Credits />
