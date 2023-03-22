<script lang="ts">
	import type { PageData } from './$types';
	import Helpdesk from '../../../components/Helpdesk/Helpdesk.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Helpdesk />
