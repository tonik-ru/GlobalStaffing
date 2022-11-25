<script lang="ts">
    import { beforeUrlChange, afterUrlChange, activeRoute } from '@roxi/routify';
	import topPageLoader from '../../../src/components/loaders/topPageLoader';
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
