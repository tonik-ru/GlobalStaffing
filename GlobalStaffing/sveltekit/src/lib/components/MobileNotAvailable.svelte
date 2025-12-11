<script lang="ts">
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import Button from '$lib/components/elements/Button.svelte';
	import { goto } from '$app/navigation';
	export let title: string = 'Mobile Not Available';
	export let message: string = 'This feature is currently not available on mobile devices. Please use a desktop device to access this feature.';
</script>

<div class="flex !h-full flex-col items-center justify-center gap-6">
	<SvgIcon icon="app/cactus" size={100} />
	<h1 class="t-6">{title}</h1>
	<p class="fs120 t-4 text-center">{message}</p>
	<Button text="Go to Dashboard" kind="primary round btn-w2" size="xl" onClick={() => goto('/')} />
</div>
