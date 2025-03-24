<script lang="ts">
	import type { PageData } from './$types';
	import Wizard from '$lib/components/Payments3/Wizard.svelte';

	export let data: PageData;
</script>

<Wizard>
	<slot />
</Wizard>


<a href="/payments/status">Status</a>