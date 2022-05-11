<script lang="ts">
	import Accounts from './Accounts.svelte';
	import Activity from './Activity.svelte';

	// import { MW } from '../../services/utilities/urls';
	// const handleMW = async () => {
	// 	fetch(MW + '/zammadGetTickets');
	// };
</script>

<!-- <span on:click={handleMW}>CALL MW</span> -->

<div class="container mainContainer">
	<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
		<div class="dash_accounts p-r col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7"><Accounts /></div>
		<div class="dash_activity col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5 body-bg"><Activity /></div>
	</div>
</div>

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
			height: 30vh;
			z-index: -1;
			background: var(--color-primary);
			display: block;
		}
	}
</style>
