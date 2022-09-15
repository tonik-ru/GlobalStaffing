<script lang="ts">
	import { goto, activeRoute } from '@roxi/routify';
	import Header from '../components/Header/Header.svelte';
	import { accountInformation } from '../services/utilities/stores';
	import { device } from '../services/utilities/general';
	import MobileMaintenance from '../components/MobileMaintenance.svelte';
	import { Boundary } from '../services/elements';

	let isPublicPage = false;

	if ($activeRoute.leaf.node.name === 'invoice') {
		isPublicPage = true;
	}

	if ((!$accountInformation || $accountInformation.loginStatus != 200) && !isPublicPage) {
		$goto('/login');
	}
</script>

<MobileMaintenance />
{#if $accountInformation && $accountInformation.loginStatus === 200}
	<Boundary silent onError={console.error}>
		<Header />
	</Boundary>
	<main class={$activeRoute.leaf?.node?.meta?.wide ? 'mt-0 mb-4' : 'my-0 my-md-4'}>
		<div class="{$activeRoute.leaf?.node?.meta?.wide ? 'container-fluid p-0' : 'container'} mainContainer">
			<Boundary silent onError={console.error}>
				<slot options={{ noScroll: true }} />
			</Boundary>
		</div>
	</main>
{:else if isPublicPage}
	<main class={$activeRoute.leaf?.node?.meta?.wide ? 'mt-0 mb-4' : 'my-4'}>
		<div class="{$activeRoute.leaf?.node?.meta?.wide ? 'container-fluid p-0' : 'container'} mainContainer">
			<Boundary silent onError={console.error}>
				<slot options={{ noScroll: true }} />
			</Boundary>
		</div>
	</main>
{/if}
