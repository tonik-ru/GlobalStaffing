<script context="module">
    import ReloadPrompt, { externalUpdatePWA } from '../../../../src/ReloadPrompt.svelte';
    import pullToRefresh from 'mobile-pull-to-refresh';
    import ptrAnimatesIos from 'mobile-pull-to-refresh/dist/styles/ios/animates';
    import { device } from '$lib/services/utilities/general';
    const customAnimates = {
		pulling: (d, opts) => {
			const adjustedDistance = d <= 50 ? 0 : d - 50;
			return ptrAnimatesIos.pulling(adjustedDistance, opts);
		},
		refreshing: ptrAnimatesIos.refreshing,
		aborting: ptrAnimatesIos.aborting,
		restoring: ptrAnimatesIos.restoring
	};

    let _device;
    const unsubscribe = device.subscribe(value => {
        _device = value;
    });
    let pull = null;

    export const pullManage = (node) => {
		try {
			if (_device.desktop) return;

			pull = pullToRefresh({
				container: document.querySelector("#bbAppShell"),
				animates: customAnimates,
				scrollable: document.querySelector("#bbAppShellMain"),
				threshold: 300,

				refresh() {
					return new Promise(async (resolve) => {
						await externalUpdatePWA();
						window.location.reload();
					});
				}
			});
		} catch (error) {
			console.error(error);
		}
	};


</script>
<script lang="ts">
    import { onMount } from "svelte";

    onMount(() => {
        console.log('PullToRefresh mounted');
    });
</script>

<div class="pull-spinner pull-to-refresh-ios__spinner">
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
    <div class="pull-to-refresh-ios__blade" />
</div>

<style>
    .pull-spinner {
		position: fixed;
		z-index: 1000;
		top: 5%;
	}
</style>
