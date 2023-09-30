<script lang="ts">
	import type { LayoutData } from './../$types';
	import Header from '$lib/components/Header/Header.svelte';
	import { page } from '$app/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import LoginLoader from '$lib/components/loaders//components/LoginLoader.svelte';
	import { contentTheme } from '$lib/services/utilities/general';
	import { themeID } from '$lib/services/utilities/stores';

	export let data: LayoutData;
</script>

{#if $permissions.isLoggedIn}
	<Header wide={false} />
	<!-- <ion-content>
		<ion-refresher slot="fixed" on:ionRefresh={() => console.log('asdsds')}>
			<ion-refresher-content />
		</ion-refresher> -->

	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-0 my-md-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
	<!-- </ion-content> -->
{:else}
	<div class="d-flex flex-column ai-c jc-c" style="height:100vh">
		<img class="bbLogo mb-3" src={`${contentTheme}/${$themeID}/logo-icon.svg`} alt="logo" height="35" />
		<LoginLoader />
	</div>
{/if}
<!-- {:else if isPublicPage}
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{/if} -->
