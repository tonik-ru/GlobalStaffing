<script lang="ts">
	import { Router, metatags, page, ready, url, params } from '@roxi/routify';
	import { routes } from '../../.routify/routes';
	import Header from './Header/Header.svelte';
	import { themeID } from '../services/utilities/stores';
	import { ModalHandler } from '../services/elements';

	$: metatags.title += $page.title;

	// let pageTitle = $page ? $page.title : '';
	// $: metatags.title = `BBA Technology${pageTitle ? pageTitle : ''}`;

	let modalOpen = false;
</script>

<svelte:head>
	<link rel="stylesheet" href="/contentTheme/{$themeID}/webapp-theme.css" />
	<title>BBA Technology</title>
</svelte:head>

<Header />
<ModalHandler bind:open={modalOpen} uniqueID={1} />
<!-- <SvgIcon icon="amazon" /> -->
<Router {routes} />

<link rel="stylesheet" href="/contentTheme/{$themeID}/webapp_low-theme.css" />
