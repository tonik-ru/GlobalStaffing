<script lang="ts">
	import ContentLoader from 'svelte-content-loader';
	export let width = "400";
	export let height = "150";
</script>

<div class="cLoad dt w100">
	<ContentLoader uniqueKey=1 width={width} height={height} primaryColor="#efefef" secondaryColor="#e5e5e5">
		<circle cx="35" cy="30" r="30" />
		<rect x="80" y="15" rx="3" ry="3" width="20%" height="10" />
		<rect x="80" y="35" rx="3" ry="3" width="80%" height="10" />
	
		<rect x="0" y="80" rx="3" ry="3" width="{width}" height="10" />
		<rect x="0" y="100" rx="3" ry="3" width="{width}" height="10" />
	  </ContentLoader>
</div>
