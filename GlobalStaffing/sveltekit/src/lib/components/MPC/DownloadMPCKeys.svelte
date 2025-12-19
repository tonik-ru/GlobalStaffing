<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { Button } from '$lib/services/elements';
	import { DownloadMPCKeyInterface, DownloadMPCKey } from '../Accounts/services';
	import { Accounts } from '../Accounts/services';
	import { fly, fade } from 'svelte/transition';

	export let open = false;

	let textArea;

	const handleTextAreaFocus = () => {
		textArea.select();
	};

	const handleDownload = async () => {
		const accounts = new Accounts();
		await accounts.downloadMPCKey($DownloadMPCKeyInterface.fileName, $DownloadMPCKeyInterface.keyString);
	};

	const handleClose = () => {
		open = false;
		$DownloadMPCKeyInterface = new DownloadMPCKey();
	};
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class="mpcgenloader protectkeys ns bg-blur floating fixed flex flex-col items-center justify-center gap-1">
		<div transition:fly={{ y: 100, duration: 500 }} class=" bg-blur b-r z3 shadow-ticket flex flex-col items-center justify-center gap-1 overflow-hidden">
			<div class="bg-blur b-r z3 flex flex-col items-center justify-center gap-1 p-4">
				<h6 class="fs130 mt-2 mb-2">Protect Your Personal Key!</h6>
				<span class="t-4 fs110 lh-sm mt-2 mb-3 text-center" style="max-width:350px">Your <b>{$DownloadMPCKeyInterface?.account?.account?.name ?? 'new'}</b> wallet is ready.</span>
				<span class="t-4 fs110 lh-sm mb-3 text-center" style="max-width:300px">Keep your personal keys safe for easy recovery or device transfers.</span>
				<div class="w-full! flex flex-col gap-1">
					<textarea bind:this={textArea} class="form-control w-full! fs80" readonly style="height:100px; max-width:350px; max-height:100px;" on:focus={handleTextAreaFocus}
						>{$DownloadMPCKeyInterface.keyString}</textarea
					>
					<Button text="Copy to clipboard" clipboard={$DownloadMPCKeyInterface.keyString} kind="transparent" className="p-0 m-0" size="xxs" icon="clipboard" />
					<span class="d-b w-full! text-muted t-4 fs80 mb-1 text-center">OR</span>
					<Button text="Download Personal Key" onClick={handleDownload} />
				</div>
				<div class="mt-3">
					<Button text="Close" kind="default" size="sm" onClick={handleClose} />
				</div>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} speed="8s" />
		</div>
	</div>
{/if}

<style>
	/* desktop only media */
	@media (min-width: 992px) {
		:global(.mpcgenloader .keyimported:hover .dropfilebox) {
			opacity: 0.7;
		}
	}

	:global(.mpcgenloader.protectkeys.floating:before) {
		position: absolute;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
		width: 100%;
		height: 100%;
		content: '';
		opacity: 0.1;
		background: linear-gradient(10deg, #f79533, #003cff, #00bbff, #a166ab, #5073b8, #5100ff, #07b39b, #6fba82);

		animation: animatedgradient 7s ease alternate infinite !important;
		-webkit-animation: animatedgradient 7s ease alternate infinite !important;
		background-size: 300% 300%;
	}
</style>
