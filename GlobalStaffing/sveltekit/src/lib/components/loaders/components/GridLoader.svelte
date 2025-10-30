<script lang="ts">
	import ContentLoader from '../ContentLoader.svelte';
	import Grid from '$components/elements/DataGrid/Grid.svelte';

	export let width = '100%';
	export let height = 'auto';
	export let columns = 5;
	export let rows = 10;
	export let cellHeight = '27px';
</script>

<div class="cLoad dt w100">
	<Grid style="width: {width}; height: {height};" rowSelectable={false} className="m0 p0">
		<div class="g-h">
			{#each Array.from({ length: columns }) as _, index}
				<div class="g-c"><ContentLoader width={100} height={10} /></div>
			{/each}
		</div>

		{#each Array.from({ length: rows }) as _, index}
			<div class="g-r ai-c" role="row" tabindex="0">
				<div class="g-c" style="height: {cellHeight}; min-height: {cellHeight}; max-height: {cellHeight}; padding:0!important">&nbsp;</div>
				<div class="g-c" style="height: {cellHeight}; min-height: {cellHeight}; max-height: {cellHeight}; padding:0!important">
					&nbsp;
					<!-- <ContentLoader width={100} height={10} /> -->
				</div>
				<div class="g-c" style="height: {cellHeight}; min-height: {cellHeight}; max-height: {cellHeight}; padding:0!important">
					&nbsp;
					<!-- <ContentLoader width={100} height={10} /> -->
				</div>
				<div class="g-c" style="height: {cellHeight}; min-height: {cellHeight}; max-height: {cellHeight}; padding:0!important">
					&nbsp;
					<!-- <ContentLoader width={100} height={10} /> -->
				</div>
				<div class="g-c" style="height: {cellHeight}; min-height: {cellHeight}; max-height: {cellHeight}; padding:0!important">
					&nbsp;
					<!-- <ContentLoader width={100} height={10} /> -->
				</div>
			</div>
		{/each}
	</Grid>
	<!-- <ContentLoader {width} {height} primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
		<circle cx="35" cy="30" r="25" />
		<rect x="80" y="15" rx="3" ry="3" width="20%" height="10" />
		<rect x="80" y="35" rx="3" ry="3" width="50%" height="10" />

		<circle cx="100%" cy="33" r="20" transform="translate(-35,0)" />
		<rect x="100%" y="25" rx="3" ry="3" width="35" height="15" transform="translate(-105,0)"  />

		<rect x="0" y="80" rx="3" ry="3" width="100%" height="10" />
		<rect x="0" y="100" rx="3" ry="3" width="80%" height="10" />
	</ContentLoader> -->
</div>
