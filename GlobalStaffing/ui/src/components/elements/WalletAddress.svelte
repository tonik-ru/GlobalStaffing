<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { SvgIcon } from '../../services/elements';
	import { device } from '../../services/utilities/general';
	import { truncate } from '../../services/utilities/format';
	export let address = '';
	export let className = '';
	export let shorten = false;
	export let shortenMobile = true;
	// export let tiny = false;

	let ref;
	let copied = false;
	let walletAddress = address;
	if (shorten || (shortenMobile && $device.mobile)) {
		walletAddress = truncate(address);
	}

	// let showFull = false;
	// const showFulladdress = () => {
	//   if (!showFull) {
	//     walletAddress = address;
	//     showFull = true;
	//   } else {
	//     walletAddress = truncate(address)
	//     showFull = false;
	//   }

	// }

	const showEnd = (el) => {
		el.focus();

		// Move the cursor to the end
		const length = el.value.length;
		el.setSelectionRange(length, length);
	};

	let minW = undefined;
	let minH = undefined;
	const handleCopy = () => {
		navigator.clipboard.writeText(address).then(function () {
			minW = ref.clientWidth;
			minH = ref.clientHeight;
			copied = true;
			setTimeout(() => {
				copied = false;
				minW = undefined;
				minH = undefined;
			}, 1500);
		});
	};
</script>

<div
	bind:this={ref}
	class="bbWA c-p {className}"
	class:active={copied}
	on:click|preventDefault|stopPropagation={handleCopy}
	style="{minW ? `min-width:${minW}px;` : ''} {minH ? `min-height:${minH}px; max-height:${minH}px;` : ''}">
	<div class="d-flex flex-row justify-content-center align-items-center">
		<div class="fs90 d-flex flex-row align-items-center gap-2">
			{walletAddress}
			<SvgIcon icon={!copied ? 'clipboard' : 'check-black'} size={14} />
			<!-- {#if !copied}
			{:else}
				<span class="fs80 t-6 d-flex flex-row gap-2 align-items-center justify-content-center"><SvgIcon icon="clipboard" size={10} /> Address Copied</span>
			{/if} -->
		</div>
		<!-- {#if !showFull} 
    {:else}
      {#if !tiny}
        <input value={walletAddress} readonly class="form-control fs85 small-text" use:showEnd/>
      {:else}
        <span class="fs90 lh-1">{walletAddress}</span>
      {/if}
    {/if} -->
		<!-- <div class="d-flex nowrap ns {!tiny ? "gap-1" : "wa_btn_g"}"> -->
		<!-- {#if (shorten || (shortenMobile && $device.mobile) )&& !showFull}
        <Button kind="default" icon="apart" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} onClick={showFulladdress} />
      {/if} -->
		<!-- <Button kind="default" icon="clipboard" iconSize={tiny ? 12 : "sm"} size={tiny ? "xxs": "sm"} data-tip="Copy to Clipboard" clipboard={address} /> -->
		<!-- </div> -->
	</div>
</div>

<style>
	:global(.wa_btn_g button) {
		margin-right: 2px;
	}

	/* DESKTOP */
	@media (min-width: 992px) {
		.bbWA {
			position: relative;
			margin-left: -6px;
			margin-right: -6px;
		}
		.bbWA > div {
			transition: all 0.2s ease;
			line-height: 1;
			padding: 3px 6px;
			position: relative;
			width: 100%;
			top: 0;
			border-radius: 25px;
		}
		.bbWA:hover > div,
		.bbWA.active > div {
			background: var(--bg-default);
			color: var(--text-color);
			box-shadow: var(--shadow-ticket);
		}
	}
</style>
