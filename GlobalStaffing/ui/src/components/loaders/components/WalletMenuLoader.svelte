<script lang="ts">
	import { ContentLoader, Lineloader } from '../../../services/loaders';
	import { device } from '../../../services/utilities/general';
	export let width = '100%';
	export let desktop = $device.desktop;
	export let height = '70';

	/* if new component, YOU MUST SET A NEW UNIQUEKEY !!! */
</script>

{#if desktop}
	<div class="cLoad dt w100">
		<ContentLoader {width} {height} primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
			<rect x="20" y="15" rx="3" ry="3" width="15%" height="18" />
			<rect x="100%" y="5" rx="20" ry="20" width="230" height="40" transform="translate(-390,0)" />
			<rect x="100%" y="5" rx="20" ry="20" width="80" height="40" transform="translate(-150,0)" />
			<circle cx="100%" cy="25" r="20" transform="translate(-40,0)" />
		</ContentLoader>
	</div>
{:else}
	<!-- <div class="dash_m_balance d-flex flex-column jc-c ai-c bg-panels pb-4 pt-3"> -->
	<div class="dash_m_balance jc-c ai-c bg-panels pb-4 pt-3">
		<span class="db fs120 mfs160 t-bold lh-1 mb-1 bg-panels-text"><Lineloader width="40%" /></span>
		<span class="db text-muted fs70 w100 lh-1 nowrap text-center text-md-start bg-panels-text">Total Available Balance</span>
		<div class="dash_toolbar d-flex flex-row gap-2 dash_settings_tb jc-between justify-content-md-end px-3 px-md-2 px-md-0 mb-2 mb-md-3 mb-md-0 pb-5" style="height:40px;">
			<div class="cLoad dt w100">
				<ContentLoader {width} {height} primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
					<circle cx="20" cy="40" r="20" />
					<rect x="100%" y="20" rx="20" ry="20" width="80" height="40" transform="translate(-80,0)" />
				</ContentLoader>
			</div>
		</div>
	</div>
{/if}
