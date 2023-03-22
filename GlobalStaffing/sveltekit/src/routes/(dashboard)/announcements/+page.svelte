<script lang="ts">
	import type { PageData } from './$types';
	import Announcements from '../../../components/Announcements/Announcements.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Announcements />
