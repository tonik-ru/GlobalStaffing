<script lang="ts">
	import Accounts from './Accounts_.svelte';
	import Activity from './Activity.svelte';

	import fetch from '../../services/utilities/fetch';
	const handleMW = async () => {
		const response = await fetch.MW('zammadGetTickets');
		const json = await response.json();
		console.log('test', json);
	};
</script>

<div class="container mainContainer">
	<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
		<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7"><Accounts /></div>
		<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5 body-bg px-2 px-md-0"><Activity /></div>
	</div>
</div>

<span class="mdn tdn db c-p" style="position:fixed; bottom:0; left:0; z-index:3; width:20px; height:20px;" on:click={handleMW}>&nbsp;</span>

<style>
	.mainContainer {
		padding: 0 !important;
	}

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		:global(body.dashboard .page_main) {
			position: relative;
		}
		:global(body.dashboard .page_main:before) {
			content: '';
			position: absolute;
			top: 0;
			left: 0;
			width: 100%;
			height: 23vh;
			z-index: -1;
			background: var(--color-primary);
			display: block;
		}
	}
</style>
