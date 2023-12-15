<script lang="ts">
	import { device } from '$lib/services/utilities/general';

	export let title: string = '';
</script>

<div class="bg-white shadow-ticket msn">
	{#if title && $device.desktop}
		<h4 class="p-4">{title}</h4>
	{/if}

	<div class="p0">
		<slot />
	</div>
</div>
