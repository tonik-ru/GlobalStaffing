<script lang="ts">
	import Header from '../components/Header/Header.svelte';
	import { accountInformation } from '../services/utilities/stores';
	import { page } from '$app/stores';
	import { afterNavigate, goto } from '$app/navigation';
	import { onMount } from 'svelte';

	let isPublicPage = false;
	let isBackoffice = false;

	if ($page.route.id === 'invoice') {
		isPublicPage = true;
	}

	onMount(() => {
		handleBackofficeMode();
	});

	afterNavigate(() => {
		handleBackofficeMode();
	});

	if ((!$accountInformation || $accountInformation.loginStatus != 200) && !isPublicPage) {
		goto('/login');
	}

	const handleBackofficeMode = () => {
		isBackoffice = $page.url.href.indexOf('backoffice') > -1 ? true : false;
	};
</script>

<!-- <MobileMaintenance /> -->
{#if $accountInformation && $accountInformation.loginStatus === 200}
	<Header wide={isBackoffice} />
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-0 my-md-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{:else if isPublicPage}
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{/if}
