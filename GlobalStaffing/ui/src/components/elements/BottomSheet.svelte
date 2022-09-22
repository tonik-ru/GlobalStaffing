<!--
    BBA Bottom Sheet
    Developer: Kawsar Ahmed
    Example of use:
      {#if open}
        <BottomSheet bind:open title="here title">
          <div>
            Slotted content here
          </div>
        </BottomSheet>
      {/if}
-->
<script lang="ts">
	import { CupertinoPane } from 'cupertino-pane';
	import { onMount } from 'svelte';

	export let open: boolean = false,
		className: string = '',
		title: string = '',
		componentClass: string = '';

	let pane;

	onMount(() => {
		pane = new CupertinoPane('.cupertino-pane', {
			backdrop: true,
			buttonDestroy: true,
			bottomClose: true,
			// onBackdropTap: () => destroyPane(),
			// onDidDismiss: () => destroyPane(),
		});
		pane.on('onBackdropTap', () => destroyPane());
		pane.on('onDidDismiss', () => destroyPane());
	});

	const showPane = () => {
		pane.present({ animate: true });
	};

	$: if (open) {
		showPane();
	}

	const destroyPane = () => {
		open = false;
		pane.destroy();
	};
</script>

<div class="bbBottomSheet {className ? className : ''}">
	<div class="cupertino-pane {componentClass ? componentClass : ''}">
		<h2>{title ? title : ''}</h2>
		<div class="content">
			<slot />
		</div>
	</div>
</div>

<style>
	.cupertino-pane {
		margin: 5px;
		padding: 10px;
		border-radius: 15px;
		/* height: 100%;  */
	}
	:global(.cupertino-pane-wrapper .destroy-button) {
		top: 20px !important;
		right: 5px !important;
	}
</style>
