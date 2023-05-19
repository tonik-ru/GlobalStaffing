<script lang="ts">
	import { onMount, tick } from 'svelte';
	import { SvgIcon } from '$lib/services/elements';
	import { eTransactionStatuses, eTransactionStatus } from '$lib/services/misc/types';

	export let status: eTransactionStatus = eTransactionStatus.Unknown;
</script>

<div class="d-flex flex-row gap-2">
	<SvgIcon icon={status === eTransactionStatus.Complete ? 'check-circle-green' : 'nopack/animated-fixed-loader'} />
	<span class="t-6">
		{eTransactionStatuses[status]}
	</span>
</div>
