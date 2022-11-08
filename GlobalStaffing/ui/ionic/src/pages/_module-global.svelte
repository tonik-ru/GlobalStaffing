<script lang="ts">
    import { beforeUrlChange, afterUrlChange } from '@roxi/routify';
	import topPageLoader from '../../../src/components/loaders/topPageLoader';
	$beforeUrlChange(() => {
		console.log('onbefore');
		topPageLoader({ open: true });
		return true;
	});
	$afterUrlChange(() => {
		console.log('onafter');
		topPageLoader({ open: false });
	});
</script>

<slot />
