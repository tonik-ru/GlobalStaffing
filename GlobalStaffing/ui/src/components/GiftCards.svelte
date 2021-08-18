<script lang="ts">
    import Dropdown from './elements/Dropdown.svelte';
	import WalletLoader from './loaders/WalletLoader.svelte';
	import LocalStorage from './utility/LocalStorage.svelte';
	// import _ from '../services/languages';
	import fetch from '../services/fetch';
    export let name = "Irena";
	let componentLoaded = false;
	setTimeout(function(){
		componentLoaded = true;
	},1000);

	navigator.storage.estimate().then(function(estimate) {
		console.log((estimate.usage / estimate.quota * 100).toFixed(2))
	});

	fetch.POST("https://www.globaltest.com/api/Site/getDictionary", {type:1, action:"test"})

</script>

{#if componentLoaded }
<Dropdown />
{:else}
<WalletLoader width={"400"} />
{/if}

<br><br>
<div style="background:{name == "Nejc" ? "aqua" : "pink"}">
<!-- Translate: <b>{_.GetLabel("test")}</b> <br> -->
This is gift cards component {name}
</div>


