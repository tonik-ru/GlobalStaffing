<script lang="ts">
	import topPageLoader from '../components/loaders/topPageLoader';
	import { beforeUrlChange, afterUrlChange, activeRoute } from '@roxi/routify';
	$beforeUrlChange((router) => {
		let routerPath = router?.route?.url;
		let activePath = $activeRoute.url;
		if (routerPath === activePath) {
			return false;
		}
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
