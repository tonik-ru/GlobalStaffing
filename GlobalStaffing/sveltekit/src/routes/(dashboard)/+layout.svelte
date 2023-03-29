<script lang="ts">
	import type { LayoutData } from './../$types';
	import Header from '../../components/Header/Header.svelte';
	import { page } from '$app/stores';
	import { permissions } from '../../services/utilities/permissions';
	import LoginLoader from '../../components/loaders//components/LoginLoader.svelte';
	import { assets } from '../../services/utilities/general';
	import { themeID } from '../../services/utilities/stores';

	export let data: LayoutData;
</script>

{#if $permissions.isLoggedIn}
	<Header wide={false} />
	<main class="{$page.data.wide ? 'mt-0 mb-0' : 'my-0 my-md-4'} flex-1 d-flex flex-column">
		<div class="{$page.data.wide ? 'container-fluid p-0' : 'container'} mainContainer d-flex flex-column flex-1">
			<slot />
		</div>
	</main>
{:else}
	<div class="d-flex flex-column ai-c jc-c" style="height:100vh">
		<img class="bbLogo mb-3" src={`${assets}/ContentTheme/${$themeID}/logo-icon.svg`} alt="logo" height="35" />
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
