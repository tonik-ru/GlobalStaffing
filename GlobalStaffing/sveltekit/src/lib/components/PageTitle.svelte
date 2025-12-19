<!-- <script lang="ts">
	import Device from '$lib/components/helpers/Device.svelte';
	import { device } from '$lib/services/utilities/general';
	export let title = '';
	export let type = 'desktop';
</script>

<Device type={type === 'all' ? ($device.mobile ? 'mobile' : $device.tablet ? 'tablet' : 'desktop') : type}>
	<div class="container-fluid pageTitleBar bg-white flex w-full! mb-5">
		<div class="container">
			<div class="pageTB_c flex justify-start items-center w-full! mt-4 gap-x-6 {$$slots.tabs ? 'mb-2' : 'mb-4'}">
				<h4 class="m0 p0 t-6">{title}</h4>
				<slot name="afterTitle" />
				<div class="justify-end ms-auto">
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
</style> -->
