<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { truncate } from '$lib/services/utilities/format';
	import { helloBar, HelloBar } from '$lib/components/elements/services';
	import { cryptoAddressValidator } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';

	export let address: string,
		coinCode: string,
		network: string,
		className = '',
		componentClass = '',
		elementClass = '',
		iconSize = 14,
		shorten = false,
		shortenMobile = true;
	// export let tiny = false;

	const browserClipboardReadSupport = navigator && navigator.clipboard && navigator.clipboard.read !== undefined ? true : false;

	onMount(async () => {
		address = cryptoAddressValidator(address, coinCode, network);
	});

	let ref: any,
		copied = false,
		walletAddress = address,
		minW: number | undefined = undefined,
		minH: number | undefined = undefined;

	if (shorten || (shortenMobile && $device.mobile)) {
		walletAddress = truncate(address);
	}

	const showEnd = (el: any) => {
		el.focus();

		// Move the cursor to the end
		const length = el.value.length;
		el.setSelectionRange(length, length);
	};

	let hbsTmr;
	let copyInProgress = false;
	const handleCopy = async () => {
		const _helloBar = new HelloBar();
		if (!_helloBar) return;
		const randomms = Math.floor(Math.random() * 100);
		if (copyInProgress) return;
		navigator.clipboard.writeText(address).then(async function () {
			copyInProgress = true;
			minW = ref.clientWidth;
			minH = ref.clientHeight;
			copied = true;
			if (browserClipboardReadSupport) {
				_helloBar.open({
					open: true,
					title: 'Address Copied',
					message: browserClipboardReadSupport ? 'Running validation checks...' : 'Make sure to double check the address before sending funds.',
					type: 'success',
					timeout: 8000
				});
			}

			clearTimeout(hbsTmr);
			hbsTmr = setTimeout(async () => {
				copied = false;
				minW = undefined;
				minH = undefined;
				copyInProgress = false;
				try {
					if (browserClipboardReadSupport) {
						const text = await navigator.clipboard.readText();
						if (text === address) {
							_helloBar.open({
								open: true,
								title: 'Address Valid',
								message: `Make sure to double check the address before sending funds.`,
								sub: `12312321321`,
								type: 'success',
								timeout: 6000
							});
						} else if (text && address) {
							_helloBar.open({
								open: true,
								title: 'Clipboard checker detected suspicious activity',
								message: `Double check the address before sending funds.`,
								type: 'error',
								timeout: 8000
							});
						}
					}
				} catch (e) {
					// console.log(e);
					// _helloBar.open({
					// 	open: true,
					// 	title: 'Validation Failed',
					// 	message: `${(e as Error)?.message ?? 'Clipboard read access not allowed. Make sure to double check the address before sending funds.'}`,
					// 	type: 'error',
					// 	timeout: 8000
					// });
				}
			}, 1255 + randomms);
		});
	};
</script>

{#if walletAddress}
	<div
		bind:this={ref}
		class="bbWA c-p {className} ns wfc nowrap"
		class:active={copied}
		on:click|preventDefault|stopPropagation={handleCopy}
		on:keyup|preventDefault|stopPropagation={(e) => e.key === 'Enter' && handleCopy()}
		role="button"
		tabindex="0"
		style="{minW ? `min-width:${minW}px;` : ''} {minH ? `min-height:${minH}px; max-height:${minH}px;` : ''}"
		data-tip={shorten && $device.desktop ? address : undefined}
	>
		<div class="flex flex-row items-center justify-center {componentClass}">
			<div class="fs90 maxW100 wb-all wrap flex w-full! flex-row items-center gap-2 {elementClass}">
				{walletAddress}
				<SvgIcon icon={!copied ? 'clipboard' : 'check-black'} size={iconSize} />
			</div>
		</div>
	</div>
{/if}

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
