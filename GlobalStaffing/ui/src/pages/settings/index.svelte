<!-- routify:meta title="Settings" -->
<script lang="ts">
	import { goto } from '@roxi/routify';
	import { device } from '../../services/utilities/general';
	if ($device.desktop) {
		$goto('/settings/personal/user', {}, { mode: 'replace' });
	}
</script>
