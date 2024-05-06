<script lang="ts">
	import Dropdown from './elements/Dropdown.svelte';
	import WalletLoader from './loaders/WalletLoader.svelte';
	// import _ from '$lib/services/languages';
	import fetch from '$lib/services/utilities/fetch';
	export let name = 'Irena';
	let componentLoaded = false;
	setTimeout(function () {
		componentLoaded = true;
	}, 1000);

	fetch.POST('getDictionary', { type: 1, action: 'test' });
</script>

{#if componentLoaded}
	<Dropdown />
{:else}
	<WalletLoader width={'400'} />
{/if}

<br /><br />
<div style="background:{name == 'Nejc' ? 'aqua' : 'pink'}">
	<!-- Translate: <b>{_.GetLabel("test")}</b> <br> -->
	This is gift cards component {name}
</div>
