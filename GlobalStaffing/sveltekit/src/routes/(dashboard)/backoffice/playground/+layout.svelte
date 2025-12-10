<script lang="ts">
	import type { LayoutData } from './$types';
	import { goto } from '$app/navigation';
	import Button from '$lib/components/elements/Button.svelte';
</script>

<div class="mb-5 flex gap-1">
	<Button text="Playground" size="sm" kind="default" onClick={() => goto('/backoffice/playground')} />
	<Button text="MPC Sign Bulk Test" size="sm" kind="default" onClick={() => goto('/backoffice/playground/mpctest')} />
	<Button text="Key Bridge Test" size="sm" kind="default" onClick={() => goto('/backoffice/playground/keybridge')} />
</div>

<slot />
