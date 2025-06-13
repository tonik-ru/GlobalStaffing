<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	export let type: string = '';

	if (type) type = type.replace(/\s/g, '').trim();
</script>

{#if ($device.mobile && type == 'mobile') || ($device.deviceSizeID === 2 && type == 'tablet') || ($device.desktop && type == 'desktop') || (($device.desktop || $device.deviceSizeID === 2) && (type == 'desktop,tablet' || type == 'tablet,desktop')) || ($device.mobile && (type == 'mobile,tablet' || type == 'tablet,mobile'))}
	<slot />
{/if}
