<script lang="ts">
	import type { LayoutData } from './$types';
	import Wizard from '$lib/components/Payments2/Wizard.svelte';

	export let data: LayoutData;
</script>

<Wizard>
	<slot />
</Wizard>
