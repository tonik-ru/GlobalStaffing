<script lang="ts">
	import { Device } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	export let title = '';
	export let type = 'desktop';
</script>

<Device type={type === 'all' ? ($device.mobile ? 'mobile' : $device.tablet ? 'tablet' : 'desktop') : type}>
	<div class="container-fluid pageTitleBar bg-white d-flex w100 mb-5">
		<div class="container">
			<div class="pageTB_c d-flex jc-s ai-c w100 mt-4 gap-x-4 {$$slots.tabs ? 'mb-2' : 'mb-4'}">
				<h2 class="m0 p0 t-6">{title}</h2>
				<slot name="afterTitle" />
				<div class="jc-e ms-auto">
					<div id="pt_btnSlot">
						<slot name="button" />
					</div>
				</div>
			</div>
			{#if $device.desktop}
				<slot name="tabs" />
				<slot name="afterTabs" />
			{/if}
		</div>
	</div>
</Device>

<Device type="mobile,tablet">
	<div class="container">
		<slot name="tabs" />
		<slot name="afterTabs" />
	</div>
</Device>

<style>
	.pageTB_c {
		min-height: var(--control-size);
	}
	.pageTitleBar {
		box-shadow: var(--shadow-menu);
	}
</style>
