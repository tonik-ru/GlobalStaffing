<!--
    BBA Tabs
    Developer: Kawsar Ahmed
    Example of use:
		<Tabs bind:tags />
       
-->
<script lang="ts">
	import { SvgIcon, Input } from '../../services/elements';
	import { scale } from 'svelte/transition';

	export let tags = [1, 2, 3, 4, 5, 6, 7];

	let results = [1, 2, 3];

	const handleTagSelect = (node) => {
		console.log(node);
	};
</script>

<div class="bbTags p-r">
	<div class="d-flex flex-row flex-wrap gap-1 align-items-center">
		<!-- <span class="text-muted">Tags:</span> -->
		<span class="btn btn-default round btn-xxxs p1 fs90" on:click={() => console.log('herer')}>
			Checking
			<SvgIcon icon="close" size={6} className="ml-1 svg-10" />
		</span>
		<span class="btn d_fltr_tbb round btn-xxxs p1 fs90" on:click={() => console.log('herer')}>
			<div class="p-r d-flex justify-content-center align-items-center p-a bg-white ss" style="border-radius: 100px; width: 150px;">
				<div class="p-r">
					<div class="searchIcon p-a ms-3 l-t50 ns ni z3" style="width:16px; height:16px;">
						<SvgIcon icon="search-find" className="svg-16 align-vt" />
					</div>
					<Input
						type="text"
						size="md"
						id="searchTags"
						componentClass="pl40 br-100"
						onKeyDown={() => console.log('here')}
						placeholder="Search tags..."
						autoComplete={[1, 2, 3, 4, 5, 6, 7, 8, 9]}
						on:select={handleTagSelect} />
				</div>
			</div>
		</span>
	</div>
</div>

<style>
</style>
