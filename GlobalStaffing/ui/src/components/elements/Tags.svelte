<!--
    BBA Tabs
    Developer: Kawsar Ahmed
    Example of use:
		<Tabs bind:tags />
       
-->
<script lang="ts">
	export let tags = [];
	import { SvgIcon, Input } from '../../services/elements';
	import { scale } from 'svelte/transition';
</script>

<div class="dash_bc_w fs80 d-flex flex-row flex-wrap gap-1 align-items-center mt-1  ps-lg-0 ps-xl-3" in:scale={{ duration: 200, start: 0.8 }}>
	<span class="text-muted">Tags:</span>
	<span class="btn btn-default d_fltr_tbb round btn-xxxs p1 fs90" on:click={() => console.log('herer')}>
		Checking
		<SvgIcon icon="close" size={6} className="ml-1 svg-10" />
	</span>
	<span class="btn d_fltr_tbb round btn-xxxs p1 fs90" on:click={() => console.log('herer')}>
		<div class="p-r d-flex justify-content-center align-items-center p-a bg-white ss" style="border-radius: 100px; width: 150px;">
			<div class="p-r">
				<div class="searchIcon p-a ms-3 l-t50 ns ni z3" style="width:16px; height:16px;">
					<SvgIcon icon="search-find" className="svg-16 align-vt" />
				</div>
				<Input type="text" size="md" id="searchTags" componentClass="pl40 br-100" onKeyDown={() => console.log('here')} placeholder="Search..." autocomplete="off" />
			</div>
		</div>
	</span>
</div>

<style>
</style>
