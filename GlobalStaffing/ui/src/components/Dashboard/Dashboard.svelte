<script lang="ts">
	import Accounts from './Accounts.svelte';
	import Activity from './Activity.svelte';
	// import { onDestroy, onMount } from 'svelte';
</script>
	<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
		<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7"><Accounts /></div>
		<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5 body-bg"><Activity /></div>
	</div>

<style>

	/* MOBILE ONLY */
	@media (max-width: 767px) {
		.dash_accounts {background: var(--bg-body);}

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
