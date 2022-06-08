<script lang="ts">
	import { Device } from './../services/elements';
	import { menus } from '../services/utilities/stores';
	export let title = '';
</script>

<Device type="desktop">
	<div class="container-fluid pageTitleBar msn m-b-1 mb-r bg-white d-flex w100 mb-5">
		<div class="container">
			<div class="pageTB_c d-flex justify-content-between i-vc w100 mt-4 {$$slots.tabs ? 'mb-2' : 'mb-4'}">
				<h2 class="m0 p0 t-6">{title}</h2>
				<div class="justify-content-end">
					<!-- <Button icon="plus" size="lg" text="Add New" className="btn-glow btn-w2"/> -->
					<div id="pt_btnSlot">
						<slot name="button" />
					</div>
				</div>
			</div>
			<slot name="tabs" />
		</div>
	</div>
</Device>
<Device type="mobile">
	<slot name="tabs" />
</Device>

<style>
	.pageTB_c {
		min-height: 45px;
	}
	.pageTitleBar {
		box-shadow: var(--shadow-menu);
	}
</style>
