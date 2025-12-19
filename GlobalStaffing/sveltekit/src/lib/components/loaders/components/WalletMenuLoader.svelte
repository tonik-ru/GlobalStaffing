<script lang="ts">
	import { ContentLoader, Lineloader } from '$lib/services/loaders';
	import { device } from '$lib/services/utilities/general';
	export let width = '100%';
	export let desktop = $device.desktop;
	export let height = '70';
</script>

{#if desktop}
	<div class="cLoad dt w-full!">
		<ContentLoader {width} {height} primaryColor="var(--loader-primary)" secondaryColor="var(--loader-secondary)">
			<rect x="20" y="15" rx="3" ry="3" width="15%" height="18" />
			<rect x="100%" y="5" rx="20" ry="20" width="230" height="40" transform="translate(-390,0)" />
			<rect x="100%" y="5" rx="20" ry="20" width="80" height="40" transform="translate(-150,0)" />
			<circle cx="100%" cy="25" r="20" transform="translate(-40,0)" />
		</ContentLoader>
	</div>
{:else}
	<div class="bg-panels w-full! items-center justify-center" style="border-radius: 25px;">
		<span class="db fs120 mfs160 t-bold lh-1 bg-panels-text mb-1 mb-3 pt-4"><Lineloader primaryColor="var(--bg-primary)" secondaryColor="var(--bg-primary-hover)" width="30%" /></span>
		<span class="db text-muted fs70 w-full! lh-1 nowrap lg:text-left bg-panels-text mt-2 text-center"></span>
		<div class="px-3 py-2" style="margin-top:163px;">
			<div class="w-full!">
				<ContentLoader {width} {height} primaryColor="var(--bg-primary)" secondaryColor="var(--bg-primary-hover)" className="br-100">
					<rect x="20" y="15" rx="3" width="100%" height="40" />
				</ContentLoader>
			</div>
		</div>
	</div>
{/if}
