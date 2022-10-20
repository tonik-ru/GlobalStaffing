<script lang="ts">
	import topPageLoader from '../components/loaders/topPageLoader';
	import { beforeUrlChange, afterUrlChange } from '@roxi/routify';
	// $beforeUrlChange(() => {
	// 	console.log('onbefore');
	// 	topPageLoader({ open: true });
	// 	return true;
	// });
	// $afterUrlChange(() => {
	// 	console.log('onafter');
	// 	topPageLoader({ open: false });
	// });
</script>

<slot options={{ noScroll: true }} />
