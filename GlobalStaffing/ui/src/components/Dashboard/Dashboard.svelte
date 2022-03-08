<script lang="ts">
	import Accounts from './Accounts.svelte';
	import Activity from './Activity.svelte';
	import fetch from 'node-fetch-cache';

	fetch('http://google.com')
  .then(response => response.text())
  .then(text => console.log(text));
</script>


<div class="container mainContainer">
	<div class="row g-0 gy-sm-3 g-lg-4 g-xl-5 pb-5">
		<div class="col col-12 col-sm-12 col-md-12 col-lg-7 col-xl-7 col-xxl-7"><Accounts/></div>
		<div class="col col-12 col-sm-12 col-md-12 col-lg-5 col-xl-5 col-xxl-5"><Activity/></div>
	</div>
</div>

<style>
	.mainContainer{padding: 0 !important;}
</style>



