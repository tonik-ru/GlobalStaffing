<script lang="ts">
	import topPageLoader from '../components/loaders/topPageLoader';
	import { beforeUrlChange, afterUrlChange } from '@roxi/routify';
	$beforeUrlChange(() => {
		topPageLoader({ open: true });
		return true;
	});
	$afterUrlChange(() => {
		topPageLoader({ open: false });
	});
</script>

<slot options={{ noScroll: true }} />
