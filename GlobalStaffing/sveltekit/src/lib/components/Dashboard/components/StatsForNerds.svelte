<script lang="ts">
	import { accountInformation, themeID } from '$lib/services/utilities/stores';
	import { isProduction, device } from '$lib/services/utilities/general';
	import { version } from '$app/environment';
	import { assets } from '$lib/services/utilities/general';
	import { onMount } from 'svelte';
	import { eTestingLevel } from '$lib/services/misc/types';

	// Remove all game-related variables and logic
</script>

{#if !isProduction || window?.location.host.startsWith('stage.') || window?.location.host.indexOf('globaltest') > -1 || $accountInformation.testingLevel === eTestingLevel.Alpha}
	<div id="neeerds" class="bg-frame p-3 ss b-r">
		<span class="t-6 fs100 db lh-sm ns">Stats For Nerds</span>
		<span class="t-5 fs75 db lh-sm mb-2 ns">Visible only for testers</span>
		<div class="d-flex flex-column fs75 lh-lg">
			<span>Version: {process.env.__AppVersionView__ ?? process.env.__AppVersion__} | {version}</span>
			<span>{$accountInformation.customerName} ({$accountInformation.cid})</span>
			<span>{$accountInformation.firstName} ({$accountInformation.uid})</span>
			<span>ThemeID: {$themeID}</span>
			<span>IconsHash: {process.env.__ICONSVERSION__}</span>
		</div>
	</div>
{/if}

<style>
	:global(#neeerds) {
		position: relative;
	}
</style>
