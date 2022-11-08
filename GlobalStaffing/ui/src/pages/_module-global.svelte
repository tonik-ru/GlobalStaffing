<script lang="ts">
	import topPageLoader from '../components/loaders/topPageLoader';
	import { beforeUrlChange, afterUrlChange } from '@roxi/routify';
	$beforeUrlChange(() => {
		// console.log('onbefore');
		topPageLoader({ open: true });
		return true;
	});
	$afterUrlChange(() => {
		// console.log('onafter');
		setTimeout(() => {
			topPageLoader({ open: false });
		}, 200);
	});
</script>

<slot />
