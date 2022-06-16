<script lang="ts">
	import ContentLoader from './ContentLoader.svelte';
	export let width = '100%';
	export let height = '150';

	/* if new component, YOU MUST SET A NEW UNIQUEKEY !!! */
</script>

<div class="cLoad dt w100">
	<ContentLoader uniqueKey={1} {width} {height} primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
		<circle cx="35" cy="30" r="25" />
		<rect x="80" y="15" rx="3" ry="3" width="20%" height="10" />
		<rect x="80" y="35" rx="3" ry="3" width="80%" height="10" />

		<rect x="0" y="80" rx="3" ry="3" width="100%" height="10" />
		<rect x="0" y="100" rx="3" ry="3" width="80%" height="10" />
	</ContentLoader>
</div>
