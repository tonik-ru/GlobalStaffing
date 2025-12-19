<script lang="ts">
	import { get } from 'svelte/store';
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount, onDestroy } from 'svelte';
	import { Button, Checkbox, SvgIcon, Tip, StepsBar, FlexParent, FlexChild, SectionReveal } from '$lib/services/elements';
	import { cancelMPCSignature } from '$lib/components/Transactions/services';
	import { MPCSystemInterface } from '$lib/components/MPC/services';
	import { DownloadMPCKeyInterface, DownloadMPCKey } from '../Accounts/services';
	import { Accounts } from '../Accounts/services';
	import NoKeyAvailableImport from '$lib/components/MPC/NoKeyAvailableImport.svelte';
	import { fly, fade, scale } from 'svelte/transition';
	import { route } from '$lib/services/utilities/stores';
	import { device } from '$lib/services/utilities/general';
	import { MPCKeyValidation } from './services';
	import { importKey } from '$lib/components/MPC/NoKeyAvailableImport.svelte';
	import { RecurringModals } from '../modals/recurringModals';
	import { themeData } from '$lib/services/utilities/stores';
	import { DashboardGroups, getAccounts } from '$components/Dashboard/services';

	export let open = false;

	const _recurringModals = new RecurringModals();

	let textArea;
	$: doneAccepted = false;
	$: verifyEnabled = false;

	$: if (open) {
		$route.allowScroll = false;
	} else {
		$route.allowScroll = true;
	}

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

	let modalContainer: HTMLElement;
	let modalContent: HTMLElement;
	let useTopAlignment = false;

	const updateAlignment = () => {
		if (modalContainer && modalContent) {
			const windowHeight = window.innerHeight;
			const contentHeight = modalContent.offsetHeight;
			useTopAlignment = contentHeight > windowHeight;
		}
	};

	onMount(() => {
		window.addEventListener('resize', updateAlignment);
		// Initial check after content is rendered
		setTimeout(updateAlignment, 0);
	});

	onDestroy(() => {
		$route.allowScroll = true;
		window.removeEventListener('resize', updateAlignment);
	});

	const handleNextStep = async () => {
		activeStep = 2;
	};

	const signFailedMessage = async () => {
		await _recurringModals.hellobar_error({ open: true, type: 'error', title: 'Your signature verification failed, please try again' });
		$MPCSystemInterface.signature.signingInProgress = false;
		$MPCSystemInterface.signature.signingSuccess = false;
		return false;
	};

	const handleSign = async (accountID: number) => {
		const key = await importKey();
		if (!key) return await signFailedMessage();
		// const _DownloadMPCKeyInterface = get(DownloadMPCKeyInterface);
		// const account = _DownloadMPCKeyInterface.account?.account ?? undefined;
		const accounts = await getAccounts();
		const account = accounts.find((a) => a.id === accountID) ?? undefined;
		if (!account) return await _recurringModals.hellobar_error({ open: true, type: 'error', title: 'Issue verifying signature, please try again' });
		const mpcKeyValidation = new MPCKeyValidation();
		const message = await mpcKeyValidation.mpcKeyValidationGetMessage(account.address ?? '');
		const start = await mpcKeyValidation.mpcKeyValidationStartSigning(message, key);
		if (!start || !message) return await signFailedMessage();
		if (Array.isArray(start) && !start[0]?.r) {
			return await signFailedMessage();
		}
		const finish = await mpcKeyValidation.mpcKeyValidationFinishSigning(start, message, account);
		if (finish) {
			await _recurringModals.hellobar_success({ open: true, type: 'success', title: 'Signature verified. Your new MPC wallet has been added to your account.' });
			handleClose();
		} else {
			await signFailedMessage();
		}
		return finish;
	};

	$: activeStep = 1;
</script>

{#if open}
	<div
		bind:this={modalContainer}
		transition:fade={{ duration: 100 }}
		class="mpcgenloader mpcVerifyPrivateKey protectkeys ns bg-blur floating overflow-x-h fixed flex flex-col gap-1 overflow-auto {$device.desktop ? 'items-center' : 'items-start'} "
		class:justify-center={!useTopAlignment}
		class:justify-start={useTopAlignment}
	>
		<div
			bind:this={modalContent}
			transition:fly={{ y: 100, duration: 500 }}
			class="mpcVerifyPrivateKeyInner mw100 step-{activeStep} bg-blur b-r z3 shadow-ticket flex flex-shrink-0 flex-col items-center justify-center gap-1 overflow-hidden"
		>
			<div class="bg-blur b-r z3 w-full! !h-full flex flex-col justify-start gap-1">
				<FlexParent direction="col" mode="app" padding={4} paddingMobile={4}>
					<FlexChild mode="header" className="mb-3 md:mb-0">
						{#if activeStep == 2 && !$MPCSystemInterface.signature.signingInProgress}
							<div class="fixed" style="z-index:10; top:13px; left:20px; ">
								<Button text="" tip="Back" icon="arrow-left" kind="transparent round" className="" onClick={() => (activeStep = 1)} />
							</div>
						{/if}
						<h3 class="fs130 md:mb-4 md:mt-0 mt-2 mb-4 flex items-center justify-center gap-2">
							<!-- <SvgIcon icon="check-circle-green" size={$device.desktop ? 24 : 42} />Your New MPC Wallet Has Been Created -->
							{#if activeStep == 1}
								Store Your Private Key
							{:else}
								Verify Signature
							{/if}
						</h3>

						<div class="w-full! AlignCenter br-100 w70 bg-blur-thin flex flex-col gap-2 p-2" style=" zoom:0.85;">
							<StepsBar
								className="mt-5"
								steps={[
									{ step: 1, name: 'Store Private Key' },
									{ step: 2, name: 'Verify Signature' }
								]}
								bind:activeStep
							/>
						</div>
					</FlexChild>

					{#if activeStep == 1}
						<FlexChild mode="content">
							<div class="flex flex-col {$device.desktop ? 'gap-1' : 'gap-2'}" in:scale={{ duration: 300, start: 0.9 }}>
								<span class="t-6 fs100 db md:mt-4 mt-4 mb-2">Your private key is essential for signing transactions and accessing your wallet.</span>
								<!-- <span class="t-6 fs110 db mt-1">Your BBK private key is essential for signing transactions and accessing your wallet. </span> -->
								<!-- <h6 class="fs100">Make sure to save and keep your <u class="">BBK private key safe!</u></h6> -->
								<!-- <span class="t-4 fs110 lh-sm text-center mb-3 mt-2" style="max-width:350px">Your <b>{$DownloadMPCKeyInterface?.account?.account?.name ?? 'new'}</b> wallet is ready.</span> -->
								<!-- <span class="t-4 fs110 lh-sm text-center mb-3" style="max-width:300px">Keep your personal keys safe for easy recovery or device transfers.</span> -->
								<div class="fs100 mmb-3 fs90 flex flex-col gap-1" style="max-width: 700px">
									<span
										>Please store your private key securely, as you’ll need it for all future transactions. You can save it in a secure vault app (e.g., 1Password) or download it as a .BBK file, a
										specially encrypted file type recognized and read only by your wallet.</span
									>
									<!-- <span class="mt-2 fs90">Optionally, you can mark this device as trusted during your first transaction, which will store your key securely on your device for future easy access.</span> -->
								</div>
								<div class="w-full! mt-mb-3 mt-2 flex flex-col gap-2 {$themeData.darkMode ? 'bg-blur-nobg' : 'bg-blur'} b-r z3 p-4">
									<span class=" t-6 db lh-1 mb-1 flex flex-col items-center gap-1 md:flex-row">
										<span class="mmb-2 fs90 flex items-center gap-1">
											<Tip
												title="Identifier Name"
												text="The identifier name combines your wallet ID with a name you choose for your wallet, helping you identify the correct key during the signing process."
											>
												<div class="flex flex-col gap-6">
													<span class="db"
														>If you are storing your private key in a secure vault, ensure you also save the identifier name to easily locate the right key, especially if you manage multiple keys.</span
													>
													<span class="db">If you are storing your private key as a BBK file, the file name will be the identifier name.</span>

													<span class="db">If you change your wallet name, it's recommended to update the identifier name in your secure vault or rename the BBK file to match.</span>
												</div>
											</Tip>
											Identifier Name:
										</span>
										<span class="user-select-all t-4 mfs110 mmb-2">{$DownloadMPCKeyInterface.fileName}</span>
									</span>
									<div class="bt-1 flex flex-col flex-col-reverse gap-6 pt-3 md:flex-row">
										<div class="flex flex-1 flex-col gap-1">
											<span class="t-6 fs90 db md:text-left mb-2 text-center">Ways to store your key</span>
											<Button
												text="Copy to Clipboard"
												iconAlign="left"
												className=""
												clipboard={$DownloadMPCKeyInterface.keyString}
												kind="primary wire {$themeData.darkMode ? 'light' : ''}"
												icon="clipboard"
											/>
											<span class="t-6 fs70 db lh-1 text-muted text-center">OR</span>
											<Button text="Download as File (BBK)" icon="outline/file-upload" kind="primary wire {$themeData.darkMode ? 'light' : ''}" onClick={handleDownload} />
											<span class="t-4 fs80 db lh-sm mt-1 text-center">For extra security, it is recommended to store the private key in a secure vault and download the file.</span>
											<SectionReveal text="Show Private Key" textOnShow="Hide Private Key" className="mt-2">
												<div class="flex flex-1 flex-col gap-1">
													<!-- <span class="t-6 fs90 db mb-2 text-center md:text-left">Your Private Key</span> -->
													<textarea bind:this={textArea} class="form-control w-full! fs80" readonly style="height:155px;" on:focus={handleTextAreaFocus}>{$DownloadMPCKeyInterface.keyString}</textarea>
												</div>
											</SectionReveal>
										</div>
									</div>
								</div>
								<!-- <div class="mt-3" style="max-width: 700px">
									<span class="t-6 fs120 db mt-1 mb-2">How will I use my key?</span>
									<span class="db">Each time you interact with your wallet, you will need to provide your private key, either by pasting it from your secure vault or uploading the BBK file.</span>
									<span class="db mt-2 fs90 lh-sm">
										Optionally, you can mark your device as trusted when providing your private key, securely storing it on the device for easier and faster future access.</span
									> 
								</div> -->
							</div>
						</FlexChild>
						<FlexChild mode="footer">
							<div class="acceptNextWrapMobile mt-3 flex flex-col items-center justify-center gap-6">
								<div class=" w80 mw100">
									<Checkbox bind:checked={doneAccepted} className="fs80" labelClass="lh-sm" text="I have securely stored my key, understand its use, and accept the risks of losing it." />
								</div>
								<Button text="Proceed" className="btn-w1 {$device.desktop ? 'w50' : 'w-full!'}" kind="primary" size={$device.desktop ? 'xl' : 'xl'} onClick={handleNextStep} disabled={!doneAccepted} />
							</div>
						</FlexChild>
					{:else}
						<FlexChild mode="content">
							<div class="!h-full" in:scale={{ duration: 300, start: 0.9 }}>
								<div class="!h-full flex flex-col items-center justify-center gap-6">
									<NoKeyAvailableImport open={true} modal={false} bind:allowProceed={verifyEnabled} />
								</div>
							</div>
						</FlexChild>
						<FlexChild mode="footer">
							<div class="mt-3 flex flex-col items-center justify-center gap-2">
								{#if $DownloadMPCKeyInterface.account?.account?.id}
									{#if activeStep === 1}
										<Button
											text="Verify Signature"
											className="btn-w1 {$device.desktop ? 'w60' : 'w-full!'}"
											kind="primary"
											size="xl"
											onClick={() => handleSign($DownloadMPCKeyInterface?.account?.account?.id ?? 0)}
											disabled={!doneAccepted}
										/>
									{:else}
										<Button
											text="Verify Signature"
											className="btn-w1 {$device.desktop ? 'w60' : 'w-full!'}"
											kind="primary"
											size="xl"
											onClick={() => handleSign($DownloadMPCKeyInterface?.account?.account?.id ?? 0)}
											disabled={!verifyEnabled}
										/>
									{/if}
								{/if}
							</div>
						</FlexChild>
					{/if}
				</FlexParent>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={8} speed="100s" />
		</div>
	</div>
{/if}

<style>
	/* desktop only media */
	@media (min-width: 992px) {
		.mpcVerifyPrivateKeyInner {
			width: 450px;
			min-height: 700px;
			transition: all 0.3s ease-in-out;
		}
		.mpcVerifyPrivateKeyInner.step-2 {
			width: 400px;
			min-height: 550px;
		}
		:global(.mpcgenloader .keyimported:hover .dropfilebox) {
			opacity: 0.7;
		}

		:global(.mpcVerifyPrivateKey) {
			min-width: 500px;
			transition: all 0.3s ease-in-out;
		}
	}

	@media (max-width: 992px) {
		/* .acceptNextWrapMobile {
			position: fixed;
			bottom: 0;
		} */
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

	.mpcgenloader {
		padding: 1rem 0; /* Add some padding to prevent content from touching the edges when aligned to top */
	}
</style>
