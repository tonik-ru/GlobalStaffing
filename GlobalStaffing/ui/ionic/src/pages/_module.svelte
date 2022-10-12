<script lang="ts">
	import { goto, activeRoute } from '@roxi/routify';
	import Header from '../../../src/components/Header/Header.svelte';
	import { accountInformation } from '../../../src/services/utilities/stores';
	import { device } from '../../../src/services/utilities/general';
	// import MobileMaintenance from '../../../src/components/MobileMaintenance.svelte';
	import { afterUrlChange } from '@roxi/routify';
	import { Boundary } from '../../../src/services/elements';
	import { onMount } from 'svelte';

	let isPublicPage = false;
	let isBackoffice = false;

	if ($activeRoute.leaf.node.name === 'invoice') {
		isPublicPage = true;
	}

	onMount(() => {
		handleBackofficeMode();
	});

	$afterUrlChange(() => {
		handleBackofficeMode();
	});

	if ((!$accountInformation || $accountInformation.loginStatus != 200) && !isPublicPage) {
		$goto('/login');
	}

	const handleBackofficeMode = () => {
		isBackoffice = $activeRoute.url.indexOf('backoffice') > -1 ? true : false;
	};
</script>

<!-- <MobileMaintenance /> -->
{#if $accountInformation && $accountInformation.loginStatus === 200}
	<Boundary silent onError={console.error}>
		<Header wide={isBackoffice} />
	</Boundary>
	<main class="{$activeRoute.leaf?.node?.meta?.wide ? 'mt-0 mb-0' : 'my-0 my-md-4'} flex-1 d-flex flex-column">
		<div class="{$activeRoute.leaf?.node?.meta?.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<Boundary silent onError={console.error}>
				<slot options={{ noScroll: true }} />
			</Boundary>
		</div>
	</main>
{:else if isPublicPage}
	<main class="{$activeRoute.leaf?.node?.meta?.wide ? 'mt-0 mb-0' : 'my-4'} flex-1 d-flex flex-column">
		<div class="{$activeRoute.leaf?.node?.meta?.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<Boundary silent onError={console.error}>
				<slot options={{ noScroll: true }} />
			</Boundary>
		</div>
	</main>
{/if}
