<script lang="ts">
	import { HeaderLoader, WalletGroupLoader, WalletMenuLoader, ActivityAndGasLoader } from '$lib/services/loaders';
	import { page } from '$app/stores';
	import { device } from '$lib/services/utilities/general';
</script>

<!-- <HeaderLoader /> -->
<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-lg-4 my-0'} flex flex-1 flex-col bg-white">
	<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer flex flex-1 flex-col">
		<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
			<div class="dash_accounts col col-sm-12 col-lg-12 col-lg-7 col-xl-7 col-xxl-7 px-md-0 relative col-12 px-0">
				<WalletMenuLoader desktop={$device.desktop} />
				<WalletGroupLoader />
				<WalletGroupLoader />
			</div>
			<div class="dash_activity col col-sm-12 col-lg-12 col-lg-5 col-xl-5 col-xxl-5 col-12">
				<ActivityAndGasLoader />
			</div>
		</div>
	</div>
</main>
