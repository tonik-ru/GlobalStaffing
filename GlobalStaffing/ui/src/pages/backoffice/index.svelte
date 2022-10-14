<script lang="ts">
	import { goto } from '@roxi/routify';
	import { device } from '../../services/utilities/general';
	if ($device.desktop) {
		$goto('/backoffice/users', {}, { mode: 'replace' });
	}
</script>

<!-- routify:meta title="Backoffice" -->
<!-- routify:meta wide=true -->
