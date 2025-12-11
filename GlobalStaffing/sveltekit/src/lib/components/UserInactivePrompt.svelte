<script lang="ts">
	import { onDestroy } from 'svelte';
	import { userInactivePromptStore, startSessionExpireCountdown } from '$lib/services/utilities/fetch';
	import { userLogoff } from './Login/services';
	import Modal from '$elements/Modal.svelte';
	import Countdown from '$elements/Countdown.svelte';
	import CanvasBlobBackground from './loaders/CanvasBlobBackground.svelte';
	export let open = false;

	const handleStay = () => {
		userInactivePromptStore.set(false);
		startSessionExpireCountdown();
	};

	const handleLogOut = (auto: boolean = true) => {
		userLogoff({ force: true, refresh: true, auto: auto });
		// location.reload();
	};

	onDestroy(() => {
		handleStay();
	});

	// if (typeof window !== 'undefined' && import.meta.hot) {
	// 	import.meta.hot.accept();
	// 	import.meta.hot.dispose(() => {
	// 		handleStay();
	// 	});
	// }
</script>

{#if open}
	<Modal
		bind:open
		title="User Inactivity"
		kind="message"
		actionText="Stay Logged In"
		closeButtonText="Log Out"
		hideCloseButton={false}
		singleAction={false}
		differentiateCloseClick={true}
		on:submit={handleStay}
		on:clickclose={() => handleLogOut(false)}
		width={460}
	>
		<div class="lh-sm z2 relative flex flex-col items-center justify-center gap-6">
			<div class="flex flex-col items-center justify-center gap-1">
				<span class="fs110 t-6 text-center">You have been inactive for 15+ minutes.</span>
				<span class="text-center">For security reasons we will log you out automatically if you don't respond to this prompt in the next 4 minutes.</span>
			</div>
			<div class="bg-blur-thin ss b-r !w-full relative mt-3 flex flex-col items-center justify-center overflow-hidden p-4">
				<Countdown className="relative z2" countdown={60} circle={false} timerClass="mb-0" on:done={() => handleLogOut(true)} />
			</div>
		</div>
		<div slot="background">
			<CanvasBlobBackground blur={4} className="absolute top-0 left-0 !w-full !h-full" width="100%" height="100%" opacity={0.2} />
		</div>
	</Modal>
{/if}
