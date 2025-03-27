<script lang="ts">
	import { onMount } from "svelte";
	import Button from '$elements/Button.svelte';
    import Portal from 'svelte-portal';
	import { fly } from "svelte/transition";
	import { quartInOut } from "svelte/easing";
	import Scrollbar from 'smooth-scrollbar';

    export let open = false;
    export let title = '';
    export let width = 550;

    let contentElement: HTMLElement;
    let scrollbar: any;

	onMount(() => {
		console.log('SideModal mounted');
		if (contentElement) {
			scrollbar = Scrollbar.init(contentElement, {
				damping: 0.1,
				thumbMinSize: 20
			});
		}
	});
	
	$: if (open && contentElement && !scrollbar) {
		// Initialize scrollbar when modal opens if not already initialized
		scrollbar = Scrollbar.init(contentElement, {
			damping: 0.1,
			thumbMinSize: 20
		});
	} else if (!open && scrollbar) {
		// Destroy scrollbar when modal closes
		scrollbar.destroy();
		scrollbar = null;
	}
	
	function handleBackdropClick() {
		open = false;
	}
	
	function stopPropagation(event: Event) {
		event.stopPropagation();
	}
</script>

<Portal target={document.body}>
{#if open}
	<div id="bbSM" class="sideModalWrap d-flex ai-s jc-e" on:click={handleBackdropClick} role="button" on:keyup={handleBackdropClick} tabindex="0">
        <div in:fly={{ duration: 200, x: 100, easing: quartInOut }} class="sideModalInner d-flex flex-column ai-s full-height p-3" on:click={stopPropagation} on:keyup={stopPropagation} role="button" tabindex="0" style="width: {width}px">
            <div class="sideModalContent d-flex flex-column bg-frame br-15 shadow_l">
                <div class="sideModalHeader d-flex jc-between ai-c w100 bb-1 px-3 py-2 bg-blur br-15" style="border-bottom-left-radius:0; border-bottom-right-radius:0">
                    <div class="sideModalTitle t-6 fs110 lh-1 ">
                        {title}
                    </div>
                    <div class="sideModalClose">
                        <Button kind="default round" icon="close" iconOnly iconSize={14} onClick={() => open = false} />
                    </div>
                </div>
                <div bind:this={contentElement} class="scrollable-content p-3">
                    <slot />
                </div>
            </div>
        </div>
	</div>
{/if}
</Portal>

<style>
    .sideModalWrap {
        position: fixed;
        top: 0;
        left: 0;
        width: 100%;
        height: 100%;
        backdrop-filter: blur(1px);
        background-color: rgba(0, 0, 0, 0.1);
        z-index: 10;
    }

    .sideModalContent {
        width: 100%;
        height: 100%;
    }
    
    .scrollable-content {
        flex: 1;
        overflow: hidden;
        position: relative;
    }
</style>
